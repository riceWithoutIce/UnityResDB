using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record GoldenResourceMeasurement(
    long ElapsedMicroseconds,
    long CpuMicroseconds,
    long ManagedAllocatedBytes,
    long WorkingSetBeforeBytes,
    long ProcessPeakWorkingSetBytes,
    long WorkingSetAfterBytes,
    long PrivateBytesBefore,
    long ObservedPeakPrivateBytes,
    long PrivateBytesAfter,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections);

internal sealed record GoldenFixtureResult(
    string Name,
    string SourcePath,
    string ResourceClass,
    string ExpectedTerminal,
    string ActualTerminal,
    bool Passed,
    string? Difference,
    string? FailureCode,
    int ExpectedFactCount,
    int ProviderFactCount,
    int ProducedBatchCount,
    int ProducedFactCount,
    int CommittedFactCount,
    int DiagnosticCount,
    int MaximumRetainedContainerDepth,
    int MaximumRetainedReferenceScalars,
    long InputBytes,
    GoldenResourceMeasurement Measurement);

internal sealed record GoldenReverseQueryResult(
    string Name,
    string TargetGuid,
    IReadOnlyList<string> ExpectedSourcePaths,
    IReadOnlyList<string> ActualSourcePaths,
    bool Passed,
    string? Difference);

internal sealed record GoldenFailureTaxonomy(string Code, int Count);

internal sealed record GoldenAnomaly(
    string Level,
    string Code,
    string Message,
    string? Fixture);

internal sealed record GoldenEnvironmentSnapshot(
    string OsDescription,
    string OsArchitecture,
    string ProcessArchitecture,
    string FrameworkDescription,
    int ProcessorCount,
    long TotalAvailableGcMemoryBytes,
    long ProjectDriveAvailableBytes,
    string FilesystemCacheState)
{
    public static GoldenEnvironmentSnapshot Capture(string projectRoot)
    {
        var driveRoot = Path.GetPathRoot(projectRoot) ?? throw new InvalidOperationException(
            "Project root has no drive root.");
        var drive = new DriveInfo(driveRoot);
        return new GoldenEnvironmentSnapshot(
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            drive.AvailableFreeSpace,
            "unknown");
    }
}

internal sealed record GoldenDiscoveryResult(
    string Schema,
    string SuiteRevision,
    string CorpusRoot,
    string ManifestPath,
    string ManifestSha256,
    int DatasetFileCount,
    long DatasetBytes,
    int ReviewedExtensionFixtureCount,
    bool NumericBudgetsLocked,
    bool ProductionIntegrationApproved,
    bool Passed,
    string Decision,
    GoldenEnvironmentSnapshot Environment,
    GoldenResourceMeasurement TotalMeasurement,
    IReadOnlyList<GoldenFixtureResult> Fixtures,
    IReadOnlyList<GoldenReverseQueryResult> ReverseQueries,
    IReadOnlyList<GoldenFailureTaxonomy> FailureTaxonomy,
    IReadOnlyList<GoldenAnomaly> Anomalies,
    int NormalizedFactCount,
    int DeduplicatedEdgeCount,
    int ProducedBatchCount,
    int RolledBackBatchCount,
    int RolledBackFactCount);

internal sealed record GoldenManifestFile(
    string LogicalPath,
    string CorpusRelativePath,
    long Bytes,
    string Sha256,
    string ResourceClass,
    string Role);

internal sealed record GoldenManifestCase(
    string Name,
    string SourcePath,
    string SourceGuid,
    string ResourceClass,
    string ReviewState,
    GoldenTerminalOutcome ExpectedTerminal,
    string? ExpectedFailureCode,
    int ExpectedProvisionalFactCount,
    IReadOnlyList<GoldenExpectedFact> ExpectedFacts,
    IReadOnlyList<string> ExpectedDiagnosticCodes);

internal sealed record GoldenCorpusManifest(
    string Schema,
    string SuiteRevision,
    string RegistryVersion,
    string ParserCandidate,
    IReadOnlyList<GoldenManifestFile> Files,
    IReadOnlyList<GoldenManifestCase> Cases,
    IReadOnlyList<GoldenReverseQueryDefinition> ReverseQueries);

internal static class GoldenDiscoverySuite
{
    public const string SuiteRevision = "unity-yaml-provider-golden-v1";

    private const long AdvisoryFixtureElapsedMicroseconds = 2_000_000;
    private const long AdvisoryFixtureAllocationBytes = 32L * 1024L * 1024L;
    private const long AdvisoryProcessGrowthBytes = 128L * 1024L * 1024L;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonSerializerOptions ManifestJsonOptions = CreateJsonOptions();

    public static GoldenDiscoveryResult Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        GoldenCorpusDefinitions.Validate();
        var corpusRunRoot = options.CreateCorpusRunRoot();
        var materialized = MaterializeCorpus(corpusRunRoot);
        var environment = GoldenEnvironmentSnapshot.Capture(options.ProjectRoot);
        var process = Process.GetCurrentProcess();
        var totalBefore = ResourceSnapshot.Capture(process);
        var totalStopwatch = Stopwatch.StartNew();
        var executions = GoldenCorpusDefinitions.Fixtures
            .Select(value => RunFixture(corpusRunRoot, value))
            .ToArray();
        var allCommittedFacts = executions
            .SelectMany(value => value.CommittedFacts)
            .ToArray();
        var reverseQueries = GoldenCorpusDefinitions.ReverseQueries
            .Select(value => RunReverseQuery(value, allCommittedFacts))
            .ToArray();
        totalStopwatch.Stop();
        var totalMeasurement = Measure(totalBefore, process, totalStopwatch.ElapsedTicks);

        var fixtureResults = executions.Select(value => value.Result).ToArray();
        var anomalies = ClassifyAnomalies(fixtureResults, reverseQueries, totalMeasurement);
        var hardGatePassed = fixtureResults.All(value => value.Passed) &&
            reverseQueries.All(value => value.Passed) &&
            anomalies.All(value => !string.Equals(value.Level, "error", StringComparison.Ordinal));
        var decision = hardGatePassed
            ? anomalies.Count == 0
                ? "ready_for_factbatch_aggregator_integration"
                : "ready_with_advisory_anomalies"
            : "stop_golden_hard_gate_failure";
        var taxonomy = fixtureResults
            .Where(value => value.FailureCode != null)
            .GroupBy(value => value.FailureCode!, StringComparer.Ordinal)
            .OrderBy(value => value.Key, StringComparer.Ordinal)
            .Select(value => new GoldenFailureTaxonomy(value.Key, value.Count()))
            .ToArray();
        var failedExecutions = executions.Where(value => !value.TerminalCanCommit).ToArray();
        var manifestPath = Path.Combine(corpusRunRoot, "manifest.json");
        return new GoldenDiscoveryResult(
            "unity-resdb-unity-yaml-provider-golden-discovery-v1",
            SuiteRevision,
            ToProjectRelative(options.ProjectRoot, corpusRunRoot),
            ToProjectRelative(options.ProjectRoot, manifestPath),
            materialized.ManifestSha256,
            materialized.Files.Count,
            materialized.Files.Sum(value => value.Bytes),
            GoldenCorpusDefinitions.Fixtures.Count(value => value.ReviewedExtensionFixture),
            NumericBudgetsLocked: false,
            ProductionIntegrationApproved: false,
            hardGatePassed,
            decision,
            environment,
            totalMeasurement,
            fixtureResults,
            reverseQueries,
            taxonomy,
            anomalies,
            allCommittedFacts.Length,
            allCommittedFacts
                .Select(value => (value.SourceGuid, value.TargetGuid, value.Relation))
                .Distinct()
                .Count(),
            fixtureResults.Sum(value => value.ProducedBatchCount),
            failedExecutions.Sum(value => value.Result.ProducedBatchCount),
            failedExecutions.Sum(value => value.Result.ProducedFactCount));
    }

    private static GoldenMaterializedCorpus MaterializeCorpus(string corpusRunRoot)
    {
        if (Directory.EnumerateFileSystemEntries(corpusRunRoot).Any())
        {
            throw new InvalidOperationException(
                $"Golden corpus run root is not empty: {corpusRunRoot}");
        }

        var files = new List<GoldenManifestFile>();
        foreach (var fixture in GoldenCorpusDefinitions.Fixtures)
        {
            WriteCorpusFile(
                corpusRunRoot,
                fixture.SourcePath,
                StrictUtf8.GetBytes(fixture.Content),
                fixture.ResourceClass,
                "provider_source",
                files);
            WriteCorpusFile(
                corpusRunRoot,
                fixture.SourcePath + ".meta",
                StrictUtf8.GetBytes(BasicMeta(fixture.SourceGuid, fixture.SourcePath)),
                "meta_identity",
                "source_identity",
                files);
        }

        foreach (var target in GoldenCorpusDefinitions.Targets)
        {
            WriteCorpusFile(
                corpusRunRoot,
                target.LogicalPath,
                target.Content,
                target.ResourceClass,
                "reference_target",
                files);
            WriteCorpusFile(
                corpusRunRoot,
                target.LogicalPath + ".meta",
                StrictUtf8.GetBytes(BasicMeta(target.Guid, target.LogicalPath)),
                "meta_identity",
                "target_identity",
                files);
        }

        var orderedFiles = files
            .OrderBy(value => value.LogicalPath, StringComparer.Ordinal)
            .ToArray();
        var cases = GoldenCorpusDefinitions.Fixtures
            .Select(value => new GoldenManifestCase(
                value.Name,
                value.SourcePath,
                value.SourceGuid,
                value.ResourceClass,
                "reviewed",
                value.ExpectedTerminal,
                value.ExpectedFailureCode,
                value.ExpectedProvisionalFactCount,
                value.ExpectedFacts,
                value.ExpectedDiagnosticCodes))
            .OrderBy(value => value.Name, StringComparer.Ordinal)
            .ToArray();
        var manifest = new GoldenCorpusManifest(
            "unity-resdb-unity-yaml-golden-corpus-v1",
            SuiteRevision,
            UnityYamlExtensionRegistry.RegistryVersion,
            YamlDotNetUnitySyntaxParser.CandidateVersion,
            orderedFiles,
            cases,
            GoldenCorpusDefinitions.ReverseQueries);
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, ManifestJsonOptions);
        var manifestPath = Path.Combine(corpusRunRoot, "manifest.json");
        WriteNewFile(manifestPath, manifestBytes);
        return new GoldenMaterializedCorpus(
            orderedFiles,
            Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant());
    }

    private static GoldenFixtureExecution RunFixture(
        string corpusRunRoot,
        GoldenFixtureDefinition definition)
    {
        var sourcePath = Path.Combine(
            corpusRunRoot,
            definition.SourcePath.Replace('/', Path.DirectorySeparatorChar));
        var limits = new FactBatchLimits(
            definition.ExpectedProvisionalFactCount > 0 ? 1 : 2,
            64 * 1024);
        var collector = new TransactionalFactCollector(limits);
        var diagnostics = new List<ReferenceDiagnostic>();
        using var cancellation = new CancellationTokenSource();
        void AcceptMessage(ProviderFileMessage message)
        {
            collector.Accept(message);
            if (definition.CancelAfterFirstBatch && message is FactBatchProduced)
            {
                cancellation.Cancel();
            }
        }

        var process = Process.GetCurrentProcess();
        var before = ResourceSnapshot.Capture(process);
        var stopwatch = Stopwatch.StartNew();
        UnityYamlProviderRunResult providerResult;
        using (var stream = new FileStream(
                   sourcePath,
                   FileMode.Open,
                   FileAccess.Read,
                   FileShare.Read))
        using (var reader = new StreamReader(
                   stream,
                   StrictUtf8,
                   detectEncodingFromByteOrderMarks: false,
                   bufferSize: 4096,
                   leaveOpen: false))
        {
            providerResult = new UnityYamlReferenceProvider().Execute(
                reader,
                "golden-" + definition.Name,
                definition.SourcePath,
                definition.SourceGuid,
                limits,
                AcceptMessage,
                diagnostics.Add,
                cancellation.Token);
        }

        stopwatch.Stop();
        var measurement = Measure(before, process, stopwatch.ElapsedTicks);
        var differences = CompareFixture(definition, providerResult, collector, diagnostics);
        var actualTerminal = TerminalName(collector.Terminal);
        var result = new GoldenFixtureResult(
            definition.Name,
            definition.SourcePath,
            definition.ResourceClass,
            ToSnakeCase(definition.ExpectedTerminal),
            actualTerminal,
            differences.Count == 0,
            differences.Count == 0 ? null : string.Join(" ", differences),
            providerResult.FailureCode,
            definition.ExpectedFacts.Count,
            providerResult.FactCount,
            collector.ProducedBatchCount,
            collector.ProducedFactCount,
            collector.CommittedFacts.Count,
            diagnostics.Count,
            providerResult.MaximumRetainedContainerDepth,
            providerResult.MaximumRetainedReferenceScalars,
            new FileInfo(sourcePath).Length,
            measurement);
        return new GoldenFixtureExecution(
            result,
            collector.CommittedFacts,
            collector.Terminal?.CanCommit == true);
    }

    private static IReadOnlyList<string> CompareFixture(
        GoldenFixtureDefinition definition,
        UnityYamlProviderRunResult providerResult,
        TransactionalFactCollector collector,
        IReadOnlyList<ReferenceDiagnostic> diagnostics)
    {
        var differences = new List<string>();
        var actualTerminal = TerminalName(collector.Terminal);
        var expectedTerminal = ToSnakeCase(definition.ExpectedTerminal);
        if (!string.Equals(actualTerminal, expectedTerminal, StringComparison.Ordinal))
        {
            differences.Add($"Expected terminal {expectedTerminal}; got {actualTerminal}.");
        }

        var expectsSuccess = definition.ExpectedTerminal == GoldenTerminalOutcome.Completed;
        if (providerResult.Success != expectsSuccess)
        {
            differences.Add(
                $"Expected success {expectsSuccess}; got {providerResult.Success}.");
        }

        if (!string.Equals(
                providerResult.FailureCode,
                definition.ExpectedFailureCode,
                StringComparison.Ordinal))
        {
            differences.Add(
                $"Expected failure {definition.ExpectedFailureCode ?? "none"}; " +
                $"got {providerResult.FailureCode ?? "none"}.");
        }

        if (expectsSuccess)
        {
            CompareFacts(definition.ExpectedFacts, collector.CommittedFacts, differences);
            if (collector.ProducedFactCount != definition.ExpectedFacts.Count)
            {
                differences.Add(
                    $"Expected {definition.ExpectedFacts.Count} produced facts; " +
                    $"got {collector.ProducedFactCount}.");
            }
        }
        else
        {
            if (collector.ProducedFactCount != definition.ExpectedProvisionalFactCount)
            {
                differences.Add(
                    $"Expected {definition.ExpectedProvisionalFactCount} provisional facts; " +
                    $"got {collector.ProducedFactCount}.");
            }

            if (collector.CommittedFacts.Count != 0)
            {
                differences.Add("A failed or cancelled file leaked committed facts.");
            }

            if (collector.Terminal?.CanCommit != false)
            {
                differences.Add("A failed or cancelled terminal was commit-eligible.");
            }
        }

        var actualDiagnostics = diagnostics.Select(value => value.Code).ToArray();
        if (!actualDiagnostics.SequenceEqual(
                definition.ExpectedDiagnosticCodes,
                StringComparer.Ordinal))
        {
            differences.Add(
                "Expected diagnostics [" +
                string.Join(',', definition.ExpectedDiagnosticCodes) +
                "]; got [" + string.Join(',', actualDiagnostics) + "].");
        }

        if (providerResult.MaximumRetainedReferenceScalars > 3)
        {
            differences.Add(
                $"Provider retained {providerResult.MaximumRetainedReferenceScalars} reference scalars.");
        }

        return differences;
    }

    private static void CompareFacts(
        IReadOnlyList<GoldenExpectedFact> expected,
        IReadOnlyList<NormalizedReferenceFact> actual,
        ICollection<string> differences)
    {
        var orderedExpected = expected.OrderBy(FactSortKey, StringComparer.Ordinal).ToArray();
        var orderedActual = actual.OrderBy(FactSortKey, StringComparer.Ordinal).ToArray();
        if (orderedExpected.Length != orderedActual.Length)
        {
            differences.Add(
                $"Expected {orderedExpected.Length} committed facts; got {orderedActual.Length}.");
            return;
        }

        for (var index = 0; index < orderedExpected.Length; index++)
        {
            var expectedFact = orderedExpected[index];
            var actualFact = orderedActual[index];
            if (FactMatches(expectedFact, actualFact))
            {
                continue;
            }

            differences.Add(
                $"Fact {index} expected {Describe(expectedFact)}; got {Describe(actualFact)}.");
        }
    }

    private static bool FactMatches(
        GoldenExpectedFact expected,
        NormalizedReferenceFact actual)
    {
        return string.Equals(expected.SourceGuid, actual.SourceGuid, StringComparison.Ordinal) &&
            string.Equals(expected.TargetGuid, actual.TargetGuid, StringComparison.Ordinal) &&
            expected.Relation == actual.Relation &&
            expected.TargetState == actual.TargetState &&
            expected.SourceDocument == actual.Evidence.SourceDocument &&
            string.Equals(expected.FieldPath, actual.Evidence.FieldPath, StringComparison.Ordinal) &&
            expected.SourceLine == actual.Evidence.SourceLine &&
            expected.SourceColumn == actual.Evidence.SourceColumn &&
            expected.TargetFileId == actual.Evidence.TargetFileId &&
            expected.SerializedType == actual.Evidence.SerializedType &&
            string.Equals(actual.Evidence.Provider, "unity_yaml_v1", StringComparison.Ordinal);
    }

    private static string FactSortKey(GoldenExpectedFact value)
    {
        return string.Join(
            '|',
            value.SourceGuid,
            value.SourceDocument.DocumentIndex.ToString("D8", CultureInfo.InvariantCulture),
            value.SourceLine.ToString("D12", CultureInfo.InvariantCulture),
            value.SourceColumn.ToString("D12", CultureInfo.InvariantCulture),
            value.FieldPath,
            value.TargetGuid);
    }

    private static string FactSortKey(NormalizedReferenceFact value)
    {
        return string.Join(
            '|',
            value.SourceGuid,
            value.Evidence.SourceDocument?.DocumentIndex.ToString("D8", CultureInfo.InvariantCulture) ?? string.Empty,
            value.Evidence.SourceLine.ToString("D12", CultureInfo.InvariantCulture),
            value.Evidence.SourceColumn.ToString("D12", CultureInfo.InvariantCulture),
            value.Evidence.FieldPath,
            value.TargetGuid);
    }

    private static string Describe(GoldenExpectedFact value)
    {
        return $"{value.SourceGuid}->{value.TargetGuid}/{ToSnakeCase(value.Relation)} " +
            $"at {value.FieldPath}:{value.SourceLine}:{value.SourceColumn} " +
            $"doc {value.SourceDocument.DocumentIndex}/{value.SourceDocument.ClassId}/" +
            $"{value.SourceDocument.Anchor}";
    }

    private static string Describe(NormalizedReferenceFact value)
    {
        var document = value.Evidence.SourceDocument;
        return $"{value.SourceGuid}->{value.TargetGuid}/{ToSnakeCase(value.Relation)} " +
            $"at {value.Evidence.FieldPath}:{value.Evidence.SourceLine}:" +
            $"{value.Evidence.SourceColumn} doc {document?.DocumentIndex}/" +
            $"{document?.ClassId}/{document?.Anchor}";
    }

    private static GoldenReverseQueryResult RunReverseQuery(
        GoldenReverseQueryDefinition definition,
        IReadOnlyList<NormalizedReferenceFact> facts)
    {
        var actual = facts
            .Where(value => string.Equals(
                value.TargetGuid,
                definition.TargetGuid,
                StringComparison.Ordinal))
            .Select(value => value.Evidence.SourcePath)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        var expected = definition.ExpectedSourcePaths
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        var passed = actual.SequenceEqual(expected, StringComparer.Ordinal);
        return new GoldenReverseQueryResult(
            definition.Name,
            definition.TargetGuid,
            expected,
            actual,
            passed,
            passed
                ? null
                : $"Expected [{string.Join(',', expected)}]; got [{string.Join(',', actual)}].");
    }

    private static IReadOnlyList<GoldenAnomaly> ClassifyAnomalies(
        IReadOnlyList<GoldenFixtureResult> fixtures,
        IReadOnlyList<GoldenReverseQueryResult> reverseQueries,
        GoldenResourceMeasurement totalMeasurement)
    {
        var anomalies = new List<GoldenAnomaly>();
        foreach (var fixture in fixtures)
        {
            if (!fixture.Passed)
            {
                anomalies.Add(new GoldenAnomaly(
                    "error",
                    "golden_fixture_difference",
                    fixture.Difference ?? "Golden fixture failed without a difference.",
                    fixture.Name));
            }

            if (fixture.Measurement.ElapsedMicroseconds > AdvisoryFixtureElapsedMicroseconds)
            {
                anomalies.Add(new GoldenAnomaly(
                    "warning",
                    "fixture_elapsed_advisory",
                    $"Fixture elapsed {fixture.Measurement.ElapsedMicroseconds} us; " +
                    $"advisory discovery threshold is {AdvisoryFixtureElapsedMicroseconds} us.",
                    fixture.Name));
            }

            if (fixture.Measurement.ManagedAllocatedBytes > AdvisoryFixtureAllocationBytes)
            {
                anomalies.Add(new GoldenAnomaly(
                    "warning",
                    "fixture_allocation_advisory",
                    $"Fixture allocated {fixture.Measurement.ManagedAllocatedBytes} bytes; " +
                    $"advisory discovery threshold is {AdvisoryFixtureAllocationBytes} bytes.",
                    fixture.Name));
            }
        }

        foreach (var query in reverseQueries.Where(value => !value.Passed))
        {
            anomalies.Add(new GoldenAnomaly(
                "error",
                "reverse_query_difference",
                query.Difference ?? "Reverse query failed without a difference.",
                query.Name));
        }

        var workingSetGrowth = Math.Max(
            0,
            totalMeasurement.WorkingSetAfterBytes - totalMeasurement.WorkingSetBeforeBytes);
        var privateGrowth = Math.Max(
            0,
            totalMeasurement.PrivateBytesAfter - totalMeasurement.PrivateBytesBefore);
        if (workingSetGrowth > AdvisoryProcessGrowthBytes ||
            privateGrowth > AdvisoryProcessGrowthBytes)
        {
            anomalies.Add(new GoldenAnomaly(
                "warning",
                "process_memory_growth_advisory",
                $"Golden run grew working/private memory by {workingSetGrowth}/" +
                $"{privateGrowth} bytes; advisory discovery threshold is " +
                $"{AdvisoryProcessGrowthBytes} bytes.",
                null));
        }

        return anomalies;
    }

    private static void WriteCorpusFile(
        string corpusRunRoot,
        string logicalPath,
        byte[] content,
        string resourceClass,
        string role,
        ICollection<GoldenManifestFile> files)
    {
        if (Path.IsPathFullyQualified(logicalPath) ||
            logicalPath.Split('/').Any(value => value is "" or "." or ".."))
        {
            throw new InvalidOperationException($"Invalid Golden logical path: {logicalPath}");
        }

        var path = Path.GetFullPath(Path.Combine(
            corpusRunRoot,
            logicalPath.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = corpusRunRoot.TrimEnd(Path.DirectorySeparatorChar) +
            Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Golden path escaped the corpus root: {logicalPath}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new InvalidOperationException(
            $"Golden path has no parent: {logicalPath}"));
        WriteNewFile(path, content);
        files.Add(new GoldenManifestFile(
            logicalPath,
            Path.GetRelativePath(corpusRunRoot, path).Replace('\\', '/'),
            content.LongLength,
            Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant(),
            resourceClass,
            role));
    }

    private static void WriteNewFile(string path, byte[] content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(content);
        stream.Flush(flushToDisk: true);
    }

    private static string BasicMeta(string guid, string logicalPath)
    {
        var importer = Path.GetExtension(logicalPath).ToLowerInvariant() switch
        {
            ".cs" => "MonoImporter",
            ".png" => "TextureImporter",
            ".shader" => "ShaderImporter",
            ".unity" => "DefaultImporter",
            ".wav" => "AudioImporter",
            _ => "NativeFormatImporter"
        };
        return "fileFormatVersion: 2\nguid: " + guid +
            "\n" + importer + ":\n  externalObjects: {}\n";
    }

    private static string TerminalName(ProviderAttemptTerminal? terminal)
    {
        if (terminal == null)
        {
            return "missing";
        }

        if (terminal.CanCommit)
        {
            return "completed";
        }

        return terminal.Cancelled ? "cancelled" : "failed";
    }

    private static GoldenResourceMeasurement Measure(
        ResourceSnapshot before,
        Process process,
        long elapsedTicks)
    {
        process.Refresh();
        var after = ResourceSnapshot.Capture(process);
        return new GoldenResourceMeasurement(
            ToMicroseconds(elapsedTicks),
            Math.Max(0, checked((after.CpuTime - before.CpuTime).Ticks / 10)),
            Math.Max(0, after.ManagedAllocatedBytes - before.ManagedAllocatedBytes),
            before.WorkingSetBytes,
            Math.Max(before.ProcessPeakWorkingSetBytes, after.ProcessPeakWorkingSetBytes),
            after.WorkingSetBytes,
            before.PrivateBytes,
            Math.Max(before.PrivateBytes, after.PrivateBytes),
            after.PrivateBytes,
            after.Gen0Collections - before.Gen0Collections,
            after.Gen1Collections - before.Gen1Collections,
            after.Gen2Collections - before.Gen2Collections);
    }

    private static string ToProjectRelative(string projectRoot, string path)
    {
        var relative = Path.GetRelativePath(projectRoot, path);
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Golden output escaped the selected Unity project.");
        }

        return relative.Replace('\\', '/');
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static string ToSnakeCase<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        return JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }

    private sealed record GoldenMaterializedCorpus(
        IReadOnlyList<GoldenManifestFile> Files,
        string ManifestSha256);

    private sealed record GoldenFixtureExecution(
        GoldenFixtureResult Result,
        IReadOnlyList<NormalizedReferenceFact> CommittedFacts,
        bool TerminalCanCommit);

    private sealed record ResourceSnapshot(
        TimeSpan CpuTime,
        long ManagedAllocatedBytes,
        long WorkingSetBytes,
        long ProcessPeakWorkingSetBytes,
        long PrivateBytes,
        int Gen0Collections,
        int Gen1Collections,
        int Gen2Collections)
    {
        public static ResourceSnapshot Capture(Process process)
        {
            process.Refresh();
            return new ResourceSnapshot(
                process.TotalProcessorTime,
                GC.GetTotalAllocatedBytes(precise: true),
                process.WorkingSet64,
                process.PeakWorkingSet64,
                process.PrivateMemorySize64,
                GC.CollectionCount(0),
                GC.CollectionCount(1),
                GC.CollectionCount(2));
        }
    }

    private sealed class TransactionalFactCollector
    {
        private readonly ProviderAttemptLifecycleValidator validator;
        private readonly List<NormalizedReferenceFact> provisionalFacts = new();
        private IReadOnlyList<NormalizedReferenceFact> committedFacts =
            Array.Empty<NormalizedReferenceFact>();

        public TransactionalFactCollector(FactBatchLimits limits)
        {
            validator = new ProviderAttemptLifecycleValidator(limits);
        }

        public ProviderAttemptTerminal? Terminal { get; private set; }

        public int ProducedBatchCount { get; private set; }

        public int ProducedFactCount { get; private set; }

        public IReadOnlyList<NormalizedReferenceFact> CommittedFacts => committedFacts;

        public void Accept(ProviderFileMessage message)
        {
            var terminal = validator.Accept(message);
            if (message is FactBatchProduced produced)
            {
                ProducedBatchCount++;
                ProducedFactCount = checked(ProducedFactCount + produced.Batch.Facts.Count);
                provisionalFacts.AddRange(produced.Batch.Facts);
            }

            if (terminal == null)
            {
                return;
            }

            Terminal = terminal;
            committedFacts = terminal.CanCommit
                ? provisionalFacts.ToArray()
                : Array.Empty<NormalizedReferenceFact>();
            provisionalFacts.Clear();
        }
    }
}
