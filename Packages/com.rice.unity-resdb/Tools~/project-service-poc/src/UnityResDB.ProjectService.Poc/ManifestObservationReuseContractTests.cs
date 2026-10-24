#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class ManifestObservationReuseContractTests
{
    public const int ExpectedFixtureCount = 16;

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        CandidateCostDiagnosticsContractTests.PrepareV2Configuration(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("observation_mixed_canonical_projection_single_reads", () => Mixed(paths)),
            ("observation_missing_conflict_overflow_before_source", () => Exclusions(paths)),
            ("observation_direct_missing_orphan_independent_checks", () => Direct(paths)),
            ("observation_pre_inventory_identity_drift", () => IdentityDrift(paths, false)),
            ("observation_post_inventory_identity_drift", () => IdentityDrift(paths, true)),
            ("observation_meta_content_stability", () => ContentDrift(paths, true)),
            ("observation_source_content_stability", () => ContentDrift(paths, false)),
            ("observation_root_exclusion_rejection", () => Ownership(paths)),
            ("observation_reparse_boundary", () => Reparse(paths)),
            ("observation_presence_actual_query_reduction", () => PresenceQueries(paths)),
            ("observation_presence_directory_typing", () => PresenceTypes(paths)),
            ("observation_presence_failure_compatibility", () => PresenceFailures(paths)),
            ("observation_presence_read_start_leaf_reparse", () => ReadStartReparse(paths)),
            ("observation_cancel_and_read_failure", () => Interrupt(paths)),
            ("observation_malformed_meta_fail_closed", () => Malformed(paths)),
            ("observation_production_routes_terminal_cleanup", () => Production(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var item in cases)
        {
            var started = Stopwatch.GetTimestamp();
            try { item.Test(); results.Add(new(item.Name, true, Elapsed(started), null)); }
            catch (Exception error)
            {
                results.Add(new(item.Name, false, Elapsed(started), error.ToString().ReplaceLineEndings(" ")));
                break;
            }
        }
        return results;
    }

    private static void Mixed(ProjectServicePaths paths)
    {
        var leases = new List<Rice.UnityResDB.StableReader.StrongFileIdentityLease>();
        var streams = new List<FileStream>();
        var materializations = 0;
        var borrowedReads = 0;
        PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) =>
        {
            Require(lease != null && lease.ContentStream.Position == 0,
                "Projected meta did not acquire one unread strong lease.");
            leases.Add(lease!); streams.Add(lease!.ContentStream);
        };
        PreparationWriterHarnessControl.ConflictTextMaterialized.Value = () => materializations++;
        PreparationWriterHarnessControl.MetaContentStreamAcquired.Value = (_, stream, borrowed) =>
        {
            Require(borrowed && ReferenceEquals(streams.Last(), stream), "Production meta content opened a separate stream.");
            borrowedReads++;
        };
        try
        {
            MixedCore(paths);
            Require(leases.Count == 4 && streams.Distinct().Count() == 4 &&
                streams.All(value => !value.CanRead) && materializations == 0 && borrowedReads == 4,
                "Ordinary production acquisition/disposal or conflict work reduction changed.");
            PreparationWriterContractTests.Observe("s1_work", new
            {
                projected_meta_acquisitions = leases.Count, owned_streams = streams.Distinct().Count(),
                disposed_streams = streams.Count(value => !value.CanRead), borrowed_content_reads = borrowedReads,
                separate_content_acquisitions = leases.Count - borrowedReads, conflict_text_materializations = materializations
            });
        }
        finally
        {
            PreparationWriterHarnessControl.MetaAcquisition.Value = null;
            PreparationWriterHarnessControl.ConflictTextMaterialized.Value = null;
            PreparationWriterHarnessControl.MetaContentStreamAcquired.Value = null;
        }
    }

    private static void MixedCore(ProjectServicePaths paths)
    {
        var input = new Input(paths, "mixed");
        input.Add("Nested/One.cs", 1, "// code\n");
        input.Add("Two.asset", 2, "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Test\n");
        input.Add("Three.custom", 3, "opaque");
        input.Add("Four.asset", 4, "\0binary");
        File.AppendAllText(input.Physical("Nested/One.cs.meta"),
            "NativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine:Material\n" +
            "      assembly: UnityEngine.CoreModule\n      name: Material\n" +
            "    second: {fileID: 2100000, guid: " + GuidFor(90) + ", type: 2}\n");
        var inventory = input.Capture();
        Require(inventory.SourceContentBytesRead == 0 && inventory.MetaContentBytesRead == 0,
            "Inventory read content.");
        var reads = new List<ProductionManifestReadObservation>();
        var records = input.Scan(inventory, reads.Add);
        var expectedClasses = new[] { "opaque", "code_target", "opaque", "yaml_candidate" };
        var expectedPaths = new[] { "Assets/Four.asset", "Assets/Nested/One.cs", "Assets/Three.custom", "Assets/Two.asset" };
        Require(records.Select(value => value.LogicalPath).SequenceEqual(expectedPaths) &&
            records.Select(value => value.ResourceClass).SequenceEqual(expectedClasses), "Canonical paths/classification drift.");
        foreach (var record in records)
        {
            var source = input.Physical(record.LogicalPath[7..]);
            var meta = File.ReadAllBytes(source + ".meta");
            var guid = record.LogicalPath.Contains("One", StringComparison.Ordinal) ? GuidFor(1) :
                record.LogicalPath.Contains("Two", StringComparison.Ordinal) ? GuidFor(2) :
                record.LogicalPath.Contains("Three", StringComparison.Ordinal) ? GuidFor(3) : GuidFor(4);
            var projection = record.MetaProjection!;
            var parsed = new Rice.UnityResDB.StableReader.MetaYamlAdapter().Parse(meta);
            var expectedEdges = parsed.Identity!.ExternalObjects.Select(value => new ManifestExternalObjectProjection(
                value.TargetGuid, value.TargetFileId, value.SerializedType, value.FirstType, value.FirstAssembly,
                value.FirstName, value.SourceLine, value.SourceColumn)).ToArray();
            Require(expectedEdges.Length == (guid == GuidFor(1) ? 1 : 0) &&
                (expectedEdges.Length == 0 || expectedEdges[0].TargetGuid == GuidFor(90)) &&
                projection.StrongIdentitySha256?.Length == 64, "Bounded external-object identity was lost.");
            var expected = new ManifestRecord(record.LogicalPath, "Assets", guid,
                expectedClasses[Array.IndexOf(expectedPaths, record.LogicalPath)], ManifestRecordState.Indexed,
                Fingerprint(source), Fingerprint(source + ".meta"),
                MetaProjection: new ManifestMetaProjection(guid,
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(meta)).ToLowerInvariant(),
                    meta.Length, expectedEdges, projection.StrongIdentitySha256));
            Require(JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions).AsSpan()
                .SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(expected, ProjectServiceJson.CanonicalOptions)),
                "Canonical Manifest fields or bounded projection changed.");
        }
        Require(reads.Count(value => value.ContentKind == "meta") == 4 &&
            reads.Count(value => value.ContentKind == "source") == 2 &&
            reads.Where(value => value.ContentKind == "meta").Sum(value => value.BytesRead) ==
                expectedPaths.Sum(value => new FileInfo(input.Physical(value[7..]) + ".meta").Length),
            "Repeated meta acquisition or source-body routing changed.");
        var published = ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("observation-canonical"),
            new ManifestScopeDescriptor(new string('a', 64), new[] { input.Root.Scope }), records,
            IndexWorkerProcess.ManifestOptions);
        Require(published.Descriptor.RecordCount == 4, "Canonical persistence/readback changed.");
    }

    private static void Exclusions(ProjectServicePaths paths)
    {
        var materializations = 0;
        PreparationWriterHarnessControl.ConflictTextMaterialized.Value = () => materializations++;
        try
        {
            ExclusionsCore(paths);
            Require(materializations == 1, "Recognized conflict bypassed strict conflict recognition.");
            PreparationWriterContractTests.Observe("s1_conflict", new { recognized_conflict_materializations = materializations });
        }
        finally { PreparationWriterHarnessControl.ConflictTextMaterialized.Value = null; }
    }

    private static void ExclusionsCore(ProjectServicePaths paths)
    {
        var input = new Input(paths, "exclusions");
        input.Add("Missing.asset", 1, "unread source");
        File.Delete(input.Physical("Missing.asset.meta"));
        input.Add("Conflict.asset", 2, "unread source");
        File.WriteAllText(input.Physical("Conflict.asset.meta"),
            "fileFormatVersion: 2\n<<<<<<< ours\nguid: " + GuidFor(2) + "\n=======\nguid: " + GuidFor(3) + "\n>>>>>>> theirs\n");
        input.Add("Overflow.asset", 4, "unread source");
        File.WriteAllText(input.Physical("Overflow.asset.meta"),
            "fileFormatVersion: 2\nguid: " + GuidFor(4) + "\nNativeFormatImporter:\n  externalObjects:\n" +
            string.Concat(Enumerable.Range(0, ManifestMetaProjection.MaximumExternalObjects + 1).Select(index =>
                "  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: Entry" + index +
                "\n    second: {fileID: 2100000, guid: " + GuidFor(90) + ", type: 2}\n")));
        var reads = new List<ProductionManifestReadObservation>();
        var conflicts = new List<string>();
        var overflow = new List<string>();
        var records = ProductionManifestScanner.EnumerateFromInventory(input.Capture().Entries,
            new[] { input.Root }, input.Matcher, CancellationToken.None, reads.Add, conflicts.Add,
            (reason, path) => overflow.Add(reason + ":" + path)).ToArray();
        Require(records.Length == 0 && reads.All(value => value.ContentKind == "meta") && reads.Count == 2 &&
            conflicts.SequenceEqual(new[] { "Assets/Conflict.asset" }) &&
            overflow.SequenceEqual(new[] { "meta_projection_overflow:Assets/Overflow.asset" }),
            "Silent/bounded exclusions read source content or changed diagnostics.");
    }

    private static void Direct(ProjectServicePaths paths)
    {
        var input = new Input(paths, "direct");
        input.Add("Missing.cs", 1, "code"); File.Delete(input.Physical("Missing.cs.meta"));
        input.Add("Orphan.asset", 2, "source"); File.Delete(input.Physical("Orphan.asset"));
        Require(input.Observe("Missing.cs")?.State == ManifestRecordState.MissingMeta &&
            input.Observe("Orphan.asset")?.State == ManifestRecordState.OrphanMeta &&
            input.Observe("Absent.cs") == null, "Independent ObservePath semantics changed.");
    }

    private static void IdentityDrift(ProjectServicePaths paths, bool duringRead)
    {
        var input = new Input(paths, "identity-" + duringRead);
        input.Add("One.cs", 1, "before"); var inventory = input.Capture();
        void Replace()
        {
            var source = input.Physical("One.cs");
            File.Move(source, source + ".retained");
            File.WriteAllText(source, "after replacement");
        }
        if (!duringRead) Replace();
        Expect("source_epoch_identity_drift", () => input.Scan(inventory,
            duringRead ? value => { if (value.ContentKind == "meta") Replace(); } : null));
    }

    private static void ContentDrift(ProjectServicePaths paths, bool meta)
    {
        var input = new Input(paths, "content-" + meta);
        input.Add("One.asset", 1, "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Test\n");
        var inventory = input.Capture();
        Expect(meta ? "meta_changed_during_scan" : "source_changed_during_scan", () => input.Scan(inventory, value =>
        {
            if (value.ContentKind == (meta ? "meta" : "source"))
                File.AppendAllText(input.Physical("One.asset" + (meta ? ".meta" : "")), "changed");
        }));
    }

    private static void Ownership(ProjectServicePaths paths)
    {
        var input = new Input(paths, "ownership"); input.Add("One.cs", 1, "code");
        Expect("source_epoch_path_unowned", () => ProductionManifestScanner.ObservePath(Array.Empty<ProductionSourceRoot>(),
            input.Matcher, "Assets/One.cs", CancellationToken.None));
        Expect("source_epoch_path_excluded", () => ProductionManifestScanner.ObservePath(new[] { input.Root },
            new ProductionExcludeMatcher(new[] { "**/AIWork/**" }), "Assets/AIWork/One.cs", CancellationToken.None));
    }

    private static void Reparse(ProjectServicePaths paths)
    {
        foreach (var after in new[] { false })
        {
            var input = new Input(paths, "reparse-" + after);
            input.Add("Nested/One.cs", 1, "code"); var inventory = input.Capture();
            var nested = input.Physical("Nested"); var moved = input.Physical("Moved");
            void Link() { Directory.Move(nested, moved); Directory.CreateSymbolicLink(nested, moved); }
            try
            {
                if (!after) Link();
                Expect("source_reparse_boundary", () => input.Scan(inventory));
                if (!after) Expect("source_reparse_boundary", () => input.Observe("Nested/One.cs"));
            }
            finally { if (Directory.Exists(moved)) Directory.Delete(nested); }
        }
    }

    private static void PresenceQueries(ProjectServicePaths paths)
    {
        var input = new Input(paths, "presence-queries"); input.Add("Nested/One.cs", 1, "code");
        var inventory = input.Capture();
        var calls = new List<(string Operation, string Path)>();
        PreparationWriterHarnessControl.PresenceQuery.Value = (operation, path) => calls.Add((operation, path));
        try
        {
            Require(input.Scan(inventory).Length == 1, "Normal input was not indexed.");
            Require(calls.Count == 9 && calls.All(value => value.Operation == "attributes") &&
                calls.GroupBy(value => value.Path).Count() == 3 &&
                calls.GroupBy(value => value.Path).All(group => group.Count() == 3),
                "Presence calls were repeated inside a boundary or reused across boundaries.");
            // Execute the retained old predicates over the same existing nodes to
            // establish actual helper API work, not an inferred syscall count.
            var legacyCalls = 0;
            for (var boundary = 0; boundary < 3; boundary++)
            {
                foreach (var path in new[] { input.Physical("Nested"), input.Physical("Nested/One.cs"),
                             input.Physical("Nested/One.cs.meta") })
                {
                    legacyCalls++; var exists = File.Exists(path);
                    if (!exists) { legacyCalls++; exists = Directory.Exists(path); }
                    if (exists) { legacyCalls++; _ = File.GetAttributes(path); }
                }
                legacyCalls += 2;
                _ = File.Exists(input.Physical("Nested/One.cs"));
                _ = File.Exists(input.Physical("Nested/One.cs.meta"));
            }
            Require(legacyCalls == 27 && calls.Count < legacyCalls, "Normal query work was not reduced.");
            PreparationWriterContractTests.Observe("presence_queries", new
            {
                boundaries = 3, visited_nodes_per_boundary = 3, actual_attribute_calls = calls.Count,
                actual_exists_calls = 0, retained_legacy_predicate_calls = legacyCalls,
                evidence_class = "generated_api_query_work_not_syscalls_or_performance"
            });
        }
        finally { PreparationWriterHarnessControl.PresenceQuery.Value = null; }
    }

    private static void PresenceTypes(ProjectServicePaths paths)
    {
        var input = new Input(paths, "presence-types");
        input.Add("SourceDirectory.asset", 1, "source");
        File.Delete(input.Physical("SourceDirectory.asset"));
        Directory.CreateDirectory(input.Physical("SourceDirectory.asset"));
        input.Add("MetaDirectory.cs", 2, "code");
        File.Delete(input.Physical("MetaDirectory.cs.meta"));
        Directory.CreateDirectory(input.Physical("MetaDirectory.cs.meta"));
        Directory.CreateDirectory(input.Physical("BothDirectory.cs"));
        Directory.CreateDirectory(input.Physical("BothDirectory.cs.meta"));
        Require(input.Observe("SourceDirectory.asset")?.State == ManifestRecordState.OrphanMeta &&
            input.Observe("MetaDirectory.cs")?.State == ManifestRecordState.MissingMeta &&
            input.Observe("BothDirectory.cs") == null,
            "An existing directory was classified as a source/meta file.");
    }

    private static void PresenceFailures(ProjectServicePaths paths)
    {
        var input = new Input(paths, "presence-failures"); input.Add("One.cs", 1, "code");
        var calls = new List<string>();
        PreparationWriterHarnessControl.PresenceQuery.Value = (operation, _) => calls.Add(operation);
        try
        {
            // Deterministic fault injection; this does not claim actual ACL evidence.
            PreparationWriterHarnessControl.PresenceAttributes.Value = path =>
                throw new UnauthorizedAccessException("presence_access_denied");
            Require(input.Observe("Absent.cs") == null && calls.SequenceEqual(new[]
                { "attributes", "file_exists", "directory_exists", "attributes", "file_exists", "directory_exists" }),
                "Suppressed-access absence compatibility changed or attributes were retried.");
            calls.Clear();
            var accessRejected = false;
            try { _ = input.Observe("One.cs"); }
            catch (UnauthorizedAccessException error) when (error.Message == "presence_access_denied") { accessRejected = true; }
            Require(accessRejected && calls.SequenceEqual(new[] { "attributes", "file_exists" }),
                "A present node suppressed an attributes failure.");

            calls.Clear();
            PreparationWriterHarnessControl.PresenceAttributes.Value = _ => throw new IOException("presence_unknown_io");
            var unknownRejected = false;
            try { _ = input.Observe("Absent.cs"); }
            catch (IOException error) when (error.Message == "presence_unknown_io") { unknownRejected = true; }
            Require(unknownRejected && calls.SequenceEqual(new[] { "attributes" }),
                "Unknown I/O became missing input or entered a retry path.");

            calls.Clear();
            PreparationWriterHarnessControl.PresenceAttributes.Value = _ => throw new FileNotFoundException("presence_missing");
            Require(input.Observe("Absent.cs") == null && calls.Count == 6,
                "Known missing input lost its bounded compatibility path.");
        }
        finally
        {
            PreparationWriterHarnessControl.PresenceQuery.Value = null;
            PreparationWriterHarnessControl.PresenceAttributes.Value = null;
        }
    }

    private static void ReadStartReparse(ProjectServicePaths paths)
    {
        var input = new Input(paths, "presence-read-start"); input.Add("One.cs", 1, "code");
        var inventory = input.Capture(); var source = input.Physical("One.cs");
        var retained = input.Physical("Retained.cs"); var observations = 0;
        PreparationWriterHarnessControl.PresenceQuery.Value = (operation, path) =>
        {
            if (operation == "attributes" && path == source && ++observations == 2)
            { File.Move(source, retained); File.CreateSymbolicLink(source, retained); }
        };
        try
        {
            Expect("source_reparse_boundary", () => input.Scan(inventory));
            Require(observations == 2, "Read-start reused the pre-Inventory attributes.");
            Expect("source_reparse_boundary", () => input.Observe("One.cs"));
        }
        finally
        {
            PreparationWriterHarnessControl.PresenceQuery.Value = null;
            if (File.Exists(retained)) File.Delete(source);
        }
    }

    private static void Interrupt(ProjectServicePaths paths)
    {
        var input = new Input(paths, "interrupt"); input.Add("One.asset", 1, "%YAML 1.1\n");
        var inventory = input.Capture();
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var cancelled = false;
        try { _ = input.Scan(inventory, token: cancellation.Token); }
        catch (OperationCanceledException) { cancelled = true; }
        Require(cancelled, "Cancellation was lost.");
        using var locked = new FileStream(input.Physical("One.asset.meta"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var rejected = false;
        try { _ = input.Scan(inventory); }
        catch (IOException) { rejected = true; }
        Require(rejected, "Unreadable meta was admitted.");
    }

    private static void Malformed(ProjectServicePaths paths)
    {
        var input = new Input(paths, "malformed"); input.Add("One.asset", 1, "unread source");
        File.WriteAllText(input.Physical("One.asset.meta"), "fileFormatVersion: 2\nguid: invalid\n");
        var reads = new List<ProductionManifestReadObservation>(); var failed = false;
        try { _ = input.Scan(input.Capture(), reads.Add); }
        catch (ProjectServiceContractException error) { failed = error.Code != "conflicted_meta" && error.Code != "meta_projection_overflow"; }
        Require(failed && reads.Count == 1 && reads[0].ContentKind == "meta", "Malformed input became an exclusion or read source.");
        foreach (var (name, content) in new[]
        {
            ("utf8", new byte[] { 0xff, 0xfe, 0xff }),
            ("bom", new byte[] { 0xef, 0xbb, 0xbf }.Concat(Encoding.UTF8.GetBytes("fileFormatVersion: 2\nguid: invalid\n")).ToArray()),
            ("ambiguous", Encoding.UTF8.GetBytes("fileFormatVersion: 2\nguid: " + GuidFor(1) + "\nguid: " + GuidFor(2) + "\n")),
            ("yaml", Encoding.UTF8.GetBytes("fileFormatVersion: 2\nguid: " + GuidFor(1) + "\nNativeFormatImporter: [unterminated\n"))
        })
        {
            var invalid = new Input(paths, "malformed-" + name); invalid.Add("One.cs", 1, "unread");
            File.WriteAllBytes(invalid.Physical("One.cs.meta"), content);
            FileStream? borrowed = null;
            PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) => borrowed = lease!.ContentStream;
            try
            {
                var rejected = false;
                try { _ = invalid.Scan(invalid.Capture()); }
                catch (ProjectServiceContractException) { rejected = true; }
                Require(rejected && borrowed != null && !borrowed.CanRead, name + " failed open or leaked its production lease.");
            }
            finally { PreparationWriterHarnessControl.MetaAcquisition.Value = null; }
        }
        foreach (var cancel in new[] { false, true })
        {
            var interrupted = new Input(paths, "acquisition-interrupt-" + cancel); interrupted.Add("One.cs", 1, "code");
            using var cancellation = new CancellationTokenSource(); FileStream? stream = null;
            PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) =>
            {
                stream = lease!.ContentStream;
                if (cancel) cancellation.Cancel(); else throw new IOException("writer_test_acquisition_io");
            };
            try
            {
                var expected = false;
                try { _ = interrupted.Scan(interrupted.Capture(), token: cancellation.Token); }
                catch (OperationCanceledException) when (cancel) { expected = true; }
                catch (IOException error) when (!cancel && error.Message == "writer_test_acquisition_io") { expected = true; }
                Require(expected && stream != null && !stream.CanRead, "Production acquisition interruption outcome/disposal changed.");
            }
            finally { PreparationWriterHarnessControl.MetaAcquisition.Value = null; }
        }
    }

    private static void Production(ProjectServicePaths paths)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(paths, "observation-production",
            NullSourceEpochProductionObserver.Instance, deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/One.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Two.asset", GuidFor(2), GuidFor(1));
        fixture.AddLargeYaml("Assets/Three.unity", GuidFor(3), GuidFor(1));
        var result = fixture.RunFullRebuild();
        Require(result.Outcome == SourceEpochOutcome.Converged && result.Published &&
            result.WorkerMetrics?.ProcessedRecordCount == 3 && result.WorkerMetrics.StableReaderMetaReadCount == 0 &&
            fixture.LastCoordinator?.LastSession?.Manifest?.Descriptor.RecordCount == 3 &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            $"Production routes/deferral/publication/cleanup changed: {result.Outcome}/{result.Reason}.");
    }

    private sealed class Input
    {
        private readonly string root;
        public ProductionSourceRoot Root { get; }
        public ProductionExcludeMatcher Matcher { get; } = new(Array.Empty<string>());
        public Input(ProjectServicePaths paths, string name)
        {
            root = paths.CreateCaseRoot("observation-" + name); Directory.CreateDirectory(root);
            var stamp = new string('b', 64);
            Root = new(new("Assets", ManifestRootKind.Assets, stamp),
                new("Assets", root, ManifestRootKind.Assets, stamp, SyntheticFixture: true));
        }
        public string Physical(string path) => Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
        public void Add(string path, int guid, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Physical(path))!);
            File.WriteAllText(Physical(path), content, new UTF8Encoding(false));
            File.WriteAllText(Physical(path + ".meta"), "fileFormatVersion: 2\nguid: " + GuidFor(guid) + "\n");
        }
        public SourceEpochInventoryCapture Capture() => new SourceEpochProductionInventory(new[] { Root }, Matcher,
            NullSourceEpochProductionObserver.Instance).CaptureAsync(SourceEpochKernel.FreezeBindingForIntegration(
                new(new[] { "Assets" }, Array.Empty<string>(), SourceEpochPathComparison.OrdinalIgnoreCase,
                    "coverage_policy", "coverage_profile", new string('a', 64))), CancellationToken.None).AsTask().GetAwaiter().GetResult();
        public ManifestRecord[] Scan(SourceEpochInventoryCapture inventory,
            Action<ProductionManifestReadObservation>? reads = null, CancellationToken token = default) =>
            ProductionManifestScanner.EnumerateFromInventory(inventory.Entries, new[] { Root }, Matcher, token, reads).ToArray();
        public ManifestRecord? Observe(string path) => ProductionManifestScanner.ObservePath(new[] { Root }, Matcher,
            "Assets/" + path, CancellationToken.None);
    }

    private static ManifestFileFingerprint Fingerprint(string path)
    { var info = new FileInfo(path); return new(info.Length, info.LastWriteTimeUtc.Ticks, null); }
    private static void Expect(string code, Action action)
    {
        try { action(); }
        catch (ProjectServiceContractException error) when (error.Code == code) { return; }
        throw new InvalidOperationException("Expected " + code);
    }
    private static string GuidFor(int value) => value.ToString("x32");
    private static long Elapsed(long started) => CandidatePhaseAttribution.ToMicroseconds(Stopwatch.GetTimestamp() - started, Stopwatch.Frequency);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
