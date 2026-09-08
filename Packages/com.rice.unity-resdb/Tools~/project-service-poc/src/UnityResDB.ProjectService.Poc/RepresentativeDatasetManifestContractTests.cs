using System.Diagnostics;
using System.Text;
using System.Text.Json;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeDatasetManifestContractTests
{
    private static readonly DateTimeOffset FixedNow = new(
        2026,
        8,
        10,
        5,
        0,
        0,
        TimeSpan.Zero);

    private static readonly (string Name, Action<TestContext> Run)[] Fixtures =
    {
        ("representative_dataset_records_are_deterministic", RecordsAreDeterministic),
        ("representative_dataset_aggregate_and_states_are_exact", AggregateAndStatesAreExact),
        ("representative_capture_receipt_counts_opaque_prefix_reads", ReceiptCountsOpaquePrefixReads),
        ("representative_capture_receipt_counts_unopened_oversized_meta_as_zero", ReceiptCountsUnopenedOversizedMetaAsZero),
        ("representative_dataset_invalid_meta_is_listed_and_continues", InvalidMetaIsListedAndContinues),
        ("representative_dataset_scope_and_excludes_are_production_aligned", ScopeAndExcludesAreProductionAligned),
        ("representative_dataset_sources_are_immutable_and_released", SourcesAreImmutableAndReleased),
        ("representative_dataset_rejects_same_length_identity_drift", RejectSameLengthIdentityDrift),
        ("representative_dataset_cancellation_removes_staging", CancellationRemovesStaging),
        ("representative_dataset_confines_and_never_replaces_output", ConfineAndNeverReplaceOutput),
        ("representative_dataset_rejects_source_reparse_points", RejectSourceReparsePoints)
    };

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths paths)
    {
        var context = new TestContext(paths);
        return Fixtures.Select(value => RunOne(context, value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        TestContext context,
        string name,
        Action<TestContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                Passed: true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                Difference: null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                Passed: false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void RecordsAreDeterministic(TestContext context)
    {
        var project = context.CreateProject("deterministic");
        project.WritePair("z.prefab", Encoding.UTF8.GetBytes("prefab-value\n"), GuidText(1));
        project.WritePair("a.txt", Encoding.UTF8.GetBytes("opaque-value\n"), GuidText(2));
        var firstOutput = project.Output("first");
        var secondOutput = project.Output("second");

        var first = context.Prepare(project, firstOutput);
        var second = context.Prepare(project, secondOutput);
        var firstRecords = File.ReadAllBytes(Path.Combine(
            firstOutput,
            RepresentativeDatasetPreparer.RecordsFileName));
        var secondRecords = File.ReadAllBytes(Path.Combine(
            secondOutput,
            RepresentativeDatasetPreparer.RecordsFileName));
        Require(firstRecords.SequenceEqual(secondRecords),
            "Repeated stable captures produced different canonical records.");
        var records = ReadRecords(firstOutput);
        Require(records.Select(value => value.LogicalPath).SequenceEqual(
                new[] { "Assets/a.txt", "Assets/z.prefab" },
                StringComparer.Ordinal),
            "Representative records were not in canonical logical-path order.");
        var firstAggregate = JsonSerializer.SerializeToUtf8Bytes(
            first.Manifest.Aggregate,
            ProjectServiceJson.CanonicalOptions);
        var secondAggregate = JsonSerializer.SerializeToUtf8Bytes(
            second.Manifest.Aggregate,
            ProjectServiceJson.CanonicalOptions);
        Require(first.Manifest.Scope.ScopeSha256 == second.Manifest.Scope.ScopeSha256 &&
            firstAggregate.SequenceEqual(secondAggregate),
            "Repeated stable captures changed deterministic descriptor fields.");
        Require(firstRecords.Length != 0 && firstRecords[^1] == (byte)'\n' &&
            !firstRecords.Contains((byte)'\r'),
            "Representative records were not canonical LF-only JSONL.");
    }

    private static void AggregateAndStatesAreExact(TestContext context)
    {
        var project = context.CreateProject("aggregate");
        var scene = project.WritePair(
            "map.unity",
            Encoding.UTF8.GetBytes("%YAML 1.1\n"),
            GuidText(10));
        var code = project.WritePair("logic.cs", new byte[4], GuidText(11));
        var opaque = project.WritePair("blob.bin", new byte[6], GuidText(12));
        project.WriteMissing("missing.prefab", new byte[7]);
        var orphanMeta = project.WriteOrphanMeta("orphan.asset", GuidText(13));

        var output = project.Output("capture");
        var result = context.Prepare(project, output);
        var aggregate = result.Manifest.Aggregate;
        Require(aggregate.RecordCount == 5 && aggregate.ResourceCount == 3 &&
            aggregate.MissingMetaCount == 1 && aggregate.OrphanMetaCount == 1,
            "Representative record-state counts are incorrect.");
        Require(aggregate.SourceBytes == 20 && aggregate.LargestSourceBytes == 10,
            "Representative indexed source arithmetic is incorrect.");
        var indexedMetaBytes = new[] { scene.MetaPath, code.MetaPath, opaque.MetaPath }
            .Sum(path => new FileInfo(path).Length);
        Require(aggregate.MetaBytes == indexedMetaBytes,
            "Representative indexed meta arithmetic is incorrect.");
        Require(aggregate.ProviderBuckets.Select(value =>
                value.ProviderKind + "/" + value.ResourceClass).SequenceEqual(
                new[]
                {
                    "opaque_identity_v1/code_target",
                    "opaque_identity_v1/opaque",
                    "unity_yaml_v1/yaml_candidate"
                },
                StringComparer.Ordinal),
            "Representative Provider buckets are missing or unsorted.");

        var records = ReadRecords(output).ToDictionary(
            value => value.LogicalPath,
            StringComparer.Ordinal);
        var missing = records["Assets/missing.prefab"];
        var orphan = records["Assets/orphan.asset"];
        Require(missing.State == ManifestRecordState.MissingMeta && missing.Guid == null &&
            missing.Source != null && missing.Meta == null,
            "missing_meta did not retain its source-only content lock.");
        Require(orphan.State == ManifestRecordState.OrphanMeta &&
            orphan.Guid == GuidText(13) && orphan.Source == null && orphan.Meta != null,
            "orphan_meta did not retain its meta-only content lock.");

        var allMetaBytes = checked(indexedMetaBytes + new FileInfo(orphanMeta).Length);
        var telemetry = result.Manifest.Telemetry;
        Require(telemetry.SourceContentBytesRead == 27,
            "Source read telemetry did not include each source hash exactly once.");
        Require(telemetry.MetaContentBytesRead == checked(3 * allMetaBytes + indexedMetaBytes),
            "Meta read telemetry did not include inventory, hash, and pair revalidation passes.");
        Require(telemetry.StableHashPassCount == 11 &&
            telemetry.FinalIdentityCheckCount == 8 &&
            telemetry.MaximumOpenStreams == 1,
            "Representative stable-read telemetry is incorrect.");
    }

    private static void ScopeAndExcludesAreProductionAligned(TestContext context)
    {
        var project = context.CreateProject("scope");
        project.WritePair("First/keep.asset", new byte[3], GuidText(20));
        project.WritePair("Second/drop.asset", new byte[5], GuidText(21));
        var output = project.Output("capture");
        var options = new RepresentativeDatasetPrepareOptions(
            project.Root,
            output,
            new[] { "Assets/Second", "Assets/First" },
            new[] { "Assets/Unused", "Assets/Second" });

        var result = context.CreatePreparer().PrepareAsync(options, CancellationToken.None)
            .GetAwaiter().GetResult();
        Require(result.Manifest.Scope.LogicalRoots.SequenceEqual(
                new[] { "Assets/First", "Assets/Second" },
                StringComparer.Ordinal) &&
            result.Manifest.Scope.Excludes.SequenceEqual(
                new[] { "Assets/Second", "Assets/Unused" },
                StringComparer.Ordinal),
            "Representative scope was not canonically sorted.");
        var records = ReadRecords(output);
        Require(records.Count == 1 && records[0].LogicalPath == "Assets/First/keep.asset",
            "Representative capture did not apply the production exclude matcher.");
    }

    private static void ReceiptCountsOpaquePrefixReads(TestContext context)
    {
        var project = context.CreateProject("receipt-opaque-prefix");
        var pair = project.WritePair(
            "binary.asset",
            new byte[] { 0xff, 0x00 },
            GuidText(40));
        var output = project.Output("capture");
        var result = context.Prepare(project, output);
        var receipt = ReadCaptureResult(project, output);

        var sourceLength = new FileInfo(pair.SourcePath).Length;
        var sourcePrefixBytes = Math.Min(
            sourceLength,
            StableReader.StableResourceClassPolicy.BinaryEvidencePrefixBytes);
        Require(ReadRecords(output).Single().ResourceClass == "opaque",
            "The binary structured-extension fixture did not remain opaque.");
        Require(receipt.Counters.SourceContentBytesRead ==
                checked(sourceLength + 2 * sourcePrefixBytes),
            "The terminal receipt did not count both actual opaque-prefix reads.");
        Require(result.Manifest.Telemetry.SourceContentBytesRead == sourceLength,
            "Legacy Dataset telemetry changed its stable-hash-only source semantics.");
    }

    private static void ReceiptCountsUnopenedOversizedMetaAsZero(TestContext context)
    {
        var project = context.CreateProject("receipt-oversized-meta");
        var source = project.WriteMissing("oversized.asset", new byte[] { 0x01 });
        var meta = source + ".meta";
        File.WriteAllBytes(
            meta,
            new byte[ProductionIndexJob.MaximumMetaBytesForScanner + 1]);

        var observedMetaBytes = 0L;
        var records = ProductionManifestScanner.Enumerate(
                ProductionSourceRootResolver.Resolve(project.Root, new[] { "Assets" }),
                new ProductionExcludeMatcher(Array.Empty<string>()),
                CancellationToken.None,
                continueOnInvalidMeta: true,
                readObserver: observation =>
                {
                    if (observation.ContentKind == "meta")
                    {
                        observedMetaBytes = checked(observedMetaBytes + observation.BytesRead);
                    }
                })
            .ToArray();
        Require(records.Length == 1 &&
                records[0].State == ManifestRecordState.InvalidMeta &&
                records[0].FailureCode == "meta_input_too_large",
            "The oversized .meta fixture did not remain an explicit invalid-meta record.");
        Require(observedMetaBytes == 0,
            "The oversized .meta inventory branch reported bytes without opening its stream.");

        var output = project.Output("capture");
        var result = context.Prepare(project, output);
        var receipt = ReadCaptureResult(project, output);
        var metaLength = new FileInfo(meta).Length;
        Require(receipt.Counters.MetaContentBytesRead == checked(2 * metaLength),
            "The terminal receipt included unopened oversized-meta inventory bytes.");
        Require(result.Manifest.Telemetry.MetaContentBytesRead == checked(4 * metaLength),
            "Legacy Dataset telemetry changed its inventory fingerprint-byte semantics.");
    }

    private static void InvalidMetaIsListedAndContinues(TestContext context)
    {
        var project = context.CreateProject("invalid-meta-continuation");
        project.WriteInvalidPair(
            "broken.asset",
            new byte[5],
            "fileFormatVersion: 2\nguid: \"unterminated\n");
        project.WritePair("valid.asset", new byte[7], GuidText(14));

        var output = project.Output("capture");
        var result = context.Prepare(project, output);
        Require(result.Manifest.Aggregate.RecordCount == 2 &&
            result.Manifest.Aggregate.ResourceCount == 1 &&
            result.Manifest.Aggregate.InvalidMetaCount == 1,
            "Invalid meta did not remain an explicit non-resource record.");

        var records = ReadRecords(output).ToDictionary(
            value => value.LogicalPath,
            StringComparer.Ordinal);
        var invalid = records["Assets/broken.asset"];
        Require(invalid.State == ManifestRecordState.InvalidMeta &&
            invalid.Guid == null && invalid.Source != null && invalid.Meta != null &&
            invalid.FailureCode == "yaml_syntax_error",
            "Invalid meta did not retain its locks and stable failure code.");
        Require(records["Assets/valid.asset"].State == ManifestRecordState.Indexed,
            "A later valid resource was not captured after invalid meta.");

        var strictFailure = RequireThrows<ProjectServiceContractException>(() =>
            ProductionManifestScanner.Enumerate(
                    ProductionSourceRootResolver.Resolve(project.Root, new[] { "Assets" }),
                    new ProductionExcludeMatcher(Array.Empty<string>()),
                    CancellationToken.None)
                .ToArray());
        Require(strictFailure.Code == "yaml_syntax_error",
            "The production scanner default no longer fails closed on invalid meta.");
    }

    private static void SourcesAreImmutableAndReleased(TestContext context)
    {
        var project = context.CreateProject("immutable");
        var pair = project.WritePair(
            "locked.prefab",
            Encoding.UTF8.GetBytes("immutable-source\n"),
            GuidText(30));
        var sourceBefore = File.ReadAllBytes(pair.SourcePath);
        var metaBefore = File.ReadAllBytes(pair.MetaPath);
        var sourceWriteBefore = File.GetLastWriteTimeUtc(pair.SourcePath).Ticks;
        var metaWriteBefore = File.GetLastWriteTimeUtc(pair.MetaPath).Ticks;

        var output = project.Output("capture");
        context.Prepare(project, output);
        Require(File.ReadAllBytes(pair.SourcePath).SequenceEqual(sourceBefore) &&
            File.ReadAllBytes(pair.MetaPath).SequenceEqual(metaBefore) &&
            File.GetLastWriteTimeUtc(pair.SourcePath).Ticks == sourceWriteBefore &&
            File.GetLastWriteTimeUtc(pair.MetaPath).Ticks == metaWriteBefore,
            "Representative preparation modified protected source bytes or timestamps.");
        using (new FileStream(
            pair.SourcePath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None))
        {
        }

        using (new FileStream(
            pair.MetaPath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None))
        {
        }

        var entries = Directory.EnumerateFileSystemEntries(output)
            .Select(Path.GetFileName)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        Require(entries.SequenceEqual(
                new[] { "manifest.json", "records-by-path.jsonl" },
                StringComparer.Ordinal),
            "Published representative dataset contains temporary files.");
    }

    private static void RejectSameLengthIdentityDrift(TestContext context)
    {
        var project = context.CreateProject("identity-drift");
        var source = project.WriteMissing("drift.bin", Encoding.ASCII.GetBytes("AAAA"));
        var originalWrite = File.GetLastWriteTimeUtc(source);
        var mutated = false;
        var preparer = context.CreatePreparer(observation =>
        {
            if (!mutated && observation.ContentKind == "source")
            {
                File.WriteAllBytes(source, Encoding.ASCII.GetBytes("BBBB"));
                File.SetLastWriteTimeUtc(source, originalWrite);
                mutated = true;
            }
        });
        var output = project.Output("capture");

        var exception = RequireThrows<ProjectServiceContractException>(() =>
            preparer.PrepareAsync(
                    project.Options(output),
                    CancellationToken.None)
                .GetAwaiter().GetResult());
        Require(exception.Code == "representative_dataset_identity_drift",
            "Same-length identity drift was not rejected by final strong revalidation.");
        Require(!Directory.Exists(output) && mutated,
            "Identity drift published a final dataset or did not run the mutation fixture.");
        project.RequireNoStaging("capture");
    }

    private static void CancellationRemovesStaging(TestContext context)
    {
        var project = context.CreateProject("cancellation");
        project.WritePair("cancel.asset", new byte[256 * 1024], GuidText(40));
        using var cancellation = new CancellationTokenSource();
        var preparer = context.CreatePreparer(_ => cancellation.Cancel());
        var output = project.Output("capture");

        _ = RequireThrows<OperationCanceledException>(() =>
            preparer.PrepareAsync(project.Options(output), cancellation.Token)
                .GetAwaiter().GetResult());
        Require(!Directory.Exists(output),
            "Cancelled representative capture published a final dataset.");
        project.RequireNoStaging("capture");
        using (new FileStream(
            Path.Combine(project.AssetsRoot, "cancel.asset"),
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None))
        {
        }
    }

    private static void ConfineAndNeverReplaceOutput(TestContext context)
    {
        var project = context.CreateProject("containment");
        project.WritePair("value.asset", new byte[8], GuidText(50));
        var outside = Path.Combine(project.Root, "Library", "outside", "dataset");
        var outsideException = RequireThrows<ProjectServiceContractException>(() =>
            context.Prepare(project, outside));
        Require(outsideException.Code == "representative_entry_path_outside_report_root",
            "Representative dataset accepted output outside its owned report root.");

        var output = project.Output("capture");
        context.Prepare(project, output);
        var manifestPath = Path.Combine(output, RepresentativeDatasetPreparer.ManifestFileName);
        var recordsPath = Path.Combine(output, RepresentativeDatasetPreparer.RecordsFileName);
        var manifestBefore = File.ReadAllBytes(manifestPath);
        var recordsBefore = File.ReadAllBytes(recordsPath);
        var replacement = RequireThrows<ProjectServiceContractException>(() =>
            context.Prepare(project, output));
        Require(replacement.Code == "representative_dataset_output_exists" &&
            File.ReadAllBytes(manifestPath).SequenceEqual(manifestBefore) &&
            File.ReadAllBytes(recordsPath).SequenceEqual(recordsBefore),
            "Representative dataset replacement was not rejected without mutation.");
        project.RequireNoStaging("capture");
    }

    private static void RejectSourceReparsePoints(TestContext context)
    {
        var project = context.CreateProject("reparse");
        var target = Path.Combine(project.Root, "ReparseTarget");
        Directory.CreateDirectory(target);
        File.WriteAllBytes(Path.Combine(target, "outside.asset"), new byte[1]);
        var link = Path.Combine(project.AssetsRoot, "Linked");
        Directory.CreateSymbolicLink(link, target);
        try
        {
            var output = project.Output("capture");
            var exception = RequireThrows<ProjectServiceContractException>(() =>
                context.Prepare(project, output));
            Require(exception.Code == "source_reparse_boundary",
                "Representative dataset source reparse point was not rejected.");
            Require(!Directory.Exists(output),
                "Reparse rejection published a representative dataset.");
            project.RequireNoStaging("capture");
        }
        finally
        {
            if (Directory.Exists(link))
            {
                Directory.Delete(link);
            }
        }
    }

    private static IReadOnlyList<RepresentativeDatasetRecord> ReadRecords(string output)
    {
        return BoundedExternalJsonlSorter.Read<RepresentativeDatasetRecord>(
                Path.Combine(output, RepresentativeDatasetPreparer.RecordsFileName),
                RepresentativeDatasetPreparer.MaximumRecordBytes)
            .ToArray();
    }

    private static RepresentativeCaptureResult ReadCaptureResult(
        SyntheticProject project,
        string output)
    {
        return new RepresentativeCaptureEvidenceStore(
                new RepresentativeDatasetPaths(project.Root, output))
            .ReadResult();
    }

    private static string GuidText(int value)
    {
        return value.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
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

        throw new InvalidDataException($"Expected {typeof(TException).Name} was not thrown.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    private static long ToMicroseconds(long ticks) =>
        checked(ticks * 1_000_000L / Stopwatch.Frequency);

    private sealed class TestContext
    {
        private readonly string root;

        public TestContext(ProjectServicePaths paths)
        {
            root = Path.Combine(
                paths.RunRoot,
                "representative-dataset-manifest-contract-tests");
            Directory.CreateDirectory(root);
        }

        public SyntheticProject CreateProject(string name)
        {
            return SyntheticProject.Create(Path.Combine(root, name));
        }

        public RepresentativeDatasetPreparer CreatePreparer(
            Action<RepresentativeDatasetHashObservation>? afterHash = null)
        {
            return new RepresentativeDatasetPreparer(
                new StableReader.StableFileReader(),
                () => FixedNow,
                () => Guid.Parse("11111111-1111-4111-8111-111111111111"),
                afterHash);
        }

        public RepresentativeDatasetPrepareResult Prepare(
            SyntheticProject project,
            string output)
        {
            return CreatePreparer().PrepareAsync(
                    project.Options(output),
                    CancellationToken.None)
                .GetAwaiter().GetResult();
        }
    }

    private sealed class SyntheticProject
    {
        private SyntheticProject(string root)
        {
            Root = root;
            AssetsRoot = Path.Combine(root, "Assets");
        }

        public string Root { get; }

        public string AssetsRoot { get; }

        public static SyntheticProject Create(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            Directory.CreateDirectory(Path.Combine(root, "Packages"));
            Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
            return new SyntheticProject(root);
        }

        public RepresentativeDatasetPrepareOptions Options(string output)
        {
            return new RepresentativeDatasetPrepareOptions(
                Root,
                output,
                new[] { "Assets" },
                Array.Empty<string>());
        }

        public string Output(string capture)
        {
            return Path.Combine(
                Root,
                "Library",
                "ResDB",
                "reports",
                "representative-project-entry-v1",
                capture,
                "dataset");
        }

        public SourcePair WritePair(string relative, byte[] content, string guid)
        {
            var source = WriteMissing(relative, content);
            var meta = source + ".meta";
            File.WriteAllText(meta, MetaText(guid), new UTF8Encoding(false));
            return new SourcePair(source, meta);
        }

        public SourcePair WriteInvalidPair(string relative, byte[] content, string metaText)
        {
            var source = WriteMissing(relative, content);
            var meta = source + ".meta";
            File.WriteAllText(meta, metaText, new UTF8Encoding(false));
            return new SourcePair(source, meta);
        }

        public string WriteMissing(string relative, byte[] content)
        {
            var source = Path.Combine(
                AssetsRoot,
                relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(source) ?? AssetsRoot);
            File.WriteAllBytes(source, content);
            return source;
        }

        public string WriteOrphanMeta(string relativeSource, string guid)
        {
            var source = Path.Combine(
                AssetsRoot,
                relativeSource.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(source) ?? AssetsRoot);
            var meta = source + ".meta";
            File.WriteAllText(meta, MetaText(guid), new UTF8Encoding(false));
            return meta;
        }

        public void RequireNoStaging(string capture)
        {
            var captureRoot = Path.GetDirectoryName(Output(capture)) ??
                throw new InvalidOperationException("Capture root is missing.");
            if (!Directory.Exists(captureRoot))
            {
                return;
            }

            Require(!Directory.EnumerateFileSystemEntries(captureRoot)
                    .Select(Path.GetFileName)
                    .Any(value => value?.StartsWith(
                        ".dataset.representative-staging-",
                        StringComparison.Ordinal) == true),
                "Representative dataset staging was not removed.");
        }

        private static string MetaText(string guid)
        {
            return "fileFormatVersion: 2\nguid: " + guid + "\nDefaultImporter:\n" +
                "  externalObjects: {}\n";
        }
    }

    private sealed record SourcePair(string SourcePath, string MetaPath);
}
