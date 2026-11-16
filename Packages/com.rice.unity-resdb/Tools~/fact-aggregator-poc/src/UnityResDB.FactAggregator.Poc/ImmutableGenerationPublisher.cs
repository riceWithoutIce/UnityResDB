using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.FactAggregator;

internal enum PublicationFailurePoint
{
    AfterCandidateCopy,
    BeforeGenerationCommit,
    AfterGenerationCommit,
    AfterActivePointerTempWrite
}

internal interface IPublicationFailureInjector
{
    void Hit(PublicationFailurePoint point);
}

internal interface IPublicationCopyObserver
{
    void CopiedBlock(int bytes);
}

internal sealed class NoPublicationFailureInjector : IPublicationFailureInjector
{
    public static readonly NoPublicationFailureInjector Instance = new();

    private NoPublicationFailureInjector()
    {
    }

    public void Hit(PublicationFailurePoint point)
    {
    }
}

internal sealed class InjectedPublicationException : IOException
{
    public InjectedPublicationException(PublicationFailurePoint point)
        : base("Injected publication failure at " + point + ".")
    {
        Point = point;
    }

    public PublicationFailurePoint Point { get; }
}

internal sealed class PublicationContractException : IOException
{
    public PublicationContractException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed record GenerationControlDocument(
    string Schema,
    string Generation,
    string DatabaseFile,
    string StagingSchema,
    string FactSchema,
    string CoverageSchema,
    string CandidateStatus,
    string LogicalContentSha256,
    string DatabaseSha256,
    long DatabaseBytes,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    int? ConflictedMetaSkippedCount = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? ConflictedMetaPaths = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    bool? ConflictedMetaPathsTruncated = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    int? MetaProjectionOverflowSkippedCount = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? MetaProjectionOverflowPaths = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    bool? MetaProjectionOverflowPathsTruncated = null)
{
    public const string ActiveSchema = "unity-resdb-external-active-v1";
    public const string ManifestSchema = "unity-resdb-external-generation-v1";
    public const string ScopedActiveSchema = "unity-resdb-external-active-v2";
    public const string ScopedManifestSchema = "unity-resdb-external-generation-v2";
    public const string MetaCoverageActiveSchema = "unity-resdb-external-active-v3";
    public const string MetaCoverageManifestSchema = "unity-resdb-external-generation-v3";
    public const string ExpectedDatabaseFile = "resdb.sqlite";

    private static readonly string[] ExactMembers =
    {
        "schema",
        "generation",
        "database_file",
        "staging_schema",
        "fact_schema",
        "coverage_schema",
        "candidate_status",
        "logical_content_sha256",
        "database_sha256",
        "database_bytes"
    };

    private static readonly string[] MetaCoverageMembers = ExactMembers.Concat(new[]
    {
        "conflicted_meta_skipped_count",
        "conflicted_meta_paths",
        "conflicted_meta_paths_truncated",
        "meta_projection_overflow_skipped_count",
        "meta_projection_overflow_paths",
        "meta_projection_overflow_paths_truncated"
    }).ToArray();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false
    };

    public GenerationControlDocument Validate(string expectedSchema)
    {
        var validKind = expectedSchema switch
        {
            ActiveSchema or ScopedActiveSchema or MetaCoverageActiveSchema =>
                Schema is ActiveSchema or ScopedActiveSchema or MetaCoverageActiveSchema,
            ManifestSchema or ScopedManifestSchema or MetaCoverageManifestSchema =>
                Schema is ManifestSchema or ScopedManifestSchema or MetaCoverageManifestSchema,
            _ => false
        };
        if (!validKind)
        {
            throw new PublicationContractException(
                "publication_schema_mismatch",
                "Publication control schema is not the expected external generation schema.");
        }

        RequireGeneration(Generation);
        var legacyCoverage = (Schema is ActiveSchema or ManifestSchema) &&
            (StagingSchema is AggregatorDatabase.SchemaIdentity or
                AggregatorDatabase.LegacySchemaIdentity) &&
            CoverageSchema == AggregatorDatabase.CoverageSchema;
        var scopedCoverage = (Schema is ScopedActiveSchema or ScopedManifestSchema) &&
            StagingSchema == AggregatorDatabase.ScopedSchemaIdentity &&
            CoverageSchema == AggregatorDatabase.ScopedCoverageSchema &&
            CandidateStatus == "valid_complete";
        var metaCoverage = (Schema is MetaCoverageActiveSchema or MetaCoverageManifestSchema) &&
            StagingSchema == AggregatorDatabase.MetaCoverageSchemaIdentity &&
            CoverageSchema == AggregatorDatabase.MetaCoverageSchema &&
            CandidateStatus == "valid_complete";
        if (DatabaseFile != ExpectedDatabaseFile ||
            (!legacyCoverage && !scopedCoverage && !metaCoverage) ||
            FactSchema != AggregatorDatabase.FactSchema ||
            CandidateStatus is not ("valid_complete" or "valid_degraded") ||
            DatabaseBytes < 1)
        {
            throw new PublicationContractException(
                "publication_descriptor_invalid",
                "Publication descriptor fields are incompatible or incomplete.");
        }

        AggregatorValue.RequireSha256(LogicalContentSha256, nameof(LogicalContentSha256));
        AggregatorValue.RequireSha256(DatabaseSha256, nameof(DatabaseSha256));
        if (metaCoverage)
        {
            if (ConflictedMetaSkippedCount is not >= 0 || ConflictedMetaPaths == null ||
                ConflictedMetaPathsTruncated == null || ConflictedMetaPaths.Count > 32 ||
                ConflictedMetaPaths.Count > ConflictedMetaSkippedCount ||
                ConflictedMetaPathsTruncated.Value !=
                    (ConflictedMetaPaths.Count < ConflictedMetaSkippedCount) ||
                ConflictedMetaPaths.Distinct(StringComparer.Ordinal).Count() !=
                    ConflictedMetaPaths.Count ||
                !ConflictedMetaPaths.SequenceEqual(
                    ConflictedMetaPaths.OrderBy(value => value, StringComparer.Ordinal)) ||
                ConflictedMetaPaths.Any(value => Path.IsPathRooted(value) || value.Length > 4096))
            {
                throw new PublicationContractException(
                    "publication_meta_coverage_invalid",
                    "Publication meta coverage evidence is invalid or unbounded.");
            }
            if (!ValidBoundedReason(MetaProjectionOverflowSkippedCount,
                    MetaProjectionOverflowPaths, MetaProjectionOverflowPathsTruncated))
            {
                throw new PublicationContractException(
                    "publication_meta_projection_coverage_invalid",
                    "Manifest projection exclusion evidence is invalid or unbounded.");
            }
        }
        else if (ConflictedMetaSkippedCount != null || ConflictedMetaPaths != null ||
                 ConflictedMetaPathsTruncated != null || MetaProjectionOverflowSkippedCount != null ||
                 MetaProjectionOverflowPaths != null || MetaProjectionOverflowPathsTruncated != null)
        {
            throw new PublicationContractException(
                "publication_meta_coverage_mixed",
                "Legacy publication controls cannot carry v2 meta coverage evidence.");
        }
        return this;
    }

    private static bool ValidBoundedReason(
        int? count,
        IReadOnlyList<string>? paths,
        bool? truncated)
    {
        return count is >= 0 && paths != null && truncated != null && paths.Count <= 32 &&
            paths.Count <= count && truncated.Value == (paths.Count < count) &&
            paths.Distinct(StringComparer.Ordinal).Count() == paths.Count &&
            paths.SequenceEqual(paths.OrderBy(value => value, StringComparer.Ordinal)) &&
            paths.All(value => !string.IsNullOrWhiteSpace(value) &&
                !Path.IsPathRooted(value) && value.Length <= 4096);
    }

    public GenerationControlDocument WithSchema(string schema)
    {
        var scoped = CoverageSchema == AggregatorDatabase.ScopedCoverageSchema;
        var metaCoverage = CoverageSchema == AggregatorDatabase.MetaCoverageSchema;
        return this with
        {
            Schema = schema switch
            {
                ActiveSchema => metaCoverage ? MetaCoverageActiveSchema :
                    scoped ? ScopedActiveSchema : ActiveSchema,
                ManifestSchema => metaCoverage ? MetaCoverageManifestSchema :
                    scoped ? ScopedManifestSchema : ManifestSchema,
                _ => schema
            }
        };
    }

    internal static bool HasSameContent(
        GenerationControlDocument left,
        GenerationControlDocument right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left.Schema == right.Schema &&
            left.Generation == right.Generation &&
            left.DatabaseFile == right.DatabaseFile &&
            left.StagingSchema == right.StagingSchema &&
            left.FactSchema == right.FactSchema &&
            left.CoverageSchema == right.CoverageSchema &&
            left.CandidateStatus == right.CandidateStatus &&
            left.LogicalContentSha256 == right.LogicalContentSha256 &&
            left.DatabaseSha256 == right.DatabaseSha256 &&
            left.DatabaseBytes == right.DatabaseBytes &&
            left.ConflictedMetaSkippedCount == right.ConflictedMetaSkippedCount &&
            SameOptionalPaths(left.ConflictedMetaPaths, right.ConflictedMetaPaths) &&
            left.ConflictedMetaPathsTruncated == right.ConflictedMetaPathsTruncated &&
            left.MetaProjectionOverflowSkippedCount == right.MetaProjectionOverflowSkippedCount &&
            SameOptionalPaths(left.MetaProjectionOverflowPaths, right.MetaProjectionOverflowPaths) &&
            left.MetaProjectionOverflowPathsTruncated == right.MetaProjectionOverflowPathsTruncated;
    }

    private static bool SameOptionalPaths(
        IReadOnlyList<string>? left,
        IReadOnlyList<string>? right)
    {
        if (left == null || right == null)
        {
            return left == null && right == null;
        }

        return left.SequenceEqual(right, StringComparer.Ordinal);
    }

    public byte[] ToCanonicalBytes()
    {
        Validate(Schema);
        var json = JsonSerializer.SerializeToUtf8Bytes(this, JsonOptions);
        var result = new byte[json.Length + 1];
        json.CopyTo(result, 0);
        result[^1] = (byte)'\n';
        return result;
    }

    public static GenerationControlDocument Parse(
        byte[] bytes,
        string expectedSchema,
        string description)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length < 2 || bytes.Length > ImmutableGenerationPublisher.MaximumControlBytes ||
            bytes[^1] != (byte)'\n')
        {
            throw new PublicationContractException(
                "publication_control_size",
                description + " is empty, oversized, or missing its canonical LF terminator.");
        }

        try
        {
            using var document = JsonDocument.Parse(bytes.AsMemory(0, bytes.Length - 1), new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 8
            });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new PublicationContractException(
                    "publication_control_shape",
                    description + " must be one JSON object.");
            }

            var schema = RequireString(root, "schema", description);
            var metaCoverage = schema is MetaCoverageActiveSchema or MetaCoverageManifestSchema;
            var expected = new HashSet<string>(
                metaCoverage ? MetaCoverageMembers : ExactMembers,
                StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (!expected.Contains(property.Name) || !seen.Add(property.Name))
                {
                    throw new PublicationContractException(
                        "publication_control_members",
                        description + " contains an unknown or duplicate member.");
                }
            }

            if (seen.Count != expected.Count)
            {
                throw new PublicationContractException(
                    "publication_control_members",
                    description + " is missing a required member.");
            }

            return new GenerationControlDocument(
                schema,
                RequireString(root, "generation", description),
                RequireString(root, "database_file", description),
                RequireString(root, "staging_schema", description),
                RequireString(root, "fact_schema", description),
                RequireString(root, "coverage_schema", description),
                RequireString(root, "candidate_status", description),
                RequireString(root, "logical_content_sha256", description),
                RequireString(root, "database_sha256", description),
                RequireInt64(root, "database_bytes", description),
                metaCoverage ? checked((int)RequireInt64(
                    root, "conflicted_meta_skipped_count", description)) : null,
                metaCoverage ? RequireStringArray(
                    root, "conflicted_meta_paths", description) : null,
                metaCoverage ? RequireBoolean(
                    root, "conflicted_meta_paths_truncated", description) : null,
                metaCoverage ? checked((int)RequireInt64(root, "meta_projection_overflow_skipped_count", description)) : null,
                metaCoverage ? RequireStringArray(root, "meta_projection_overflow_paths", description) : null,
                metaCoverage ? RequireBoolean(root, "meta_projection_overflow_paths_truncated", description) : null)
                .Validate(expectedSchema);
        }
        catch (JsonException exception)
        {
            throw new PublicationContractException(
                "publication_control_json",
                description + " is not strict JSON: " + exception.Message);
        }
    }

    public static void RequireGeneration(string generation)
    {
        if (generation == null ||
            !Guid.TryParseExact(generation, "D", out var parsed) ||
            parsed.ToString("D") != generation ||
            generation[14] != '4' ||
            generation[19] is not ('8' or '9' or 'a' or 'b'))
        {
            throw new PublicationContractException(
                "publication_generation_invalid",
                "Generation must be a canonical lowercase UUID v4.");
        }
    }

    private static string RequireString(
        JsonElement root,
        string name,
        string description)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind != JsonValueKind.String || value.GetString() is not { } text)
        {
            throw new PublicationContractException(
                "publication_control_type",
                description + "." + name + " must be a string.");
        }

        return text;
    }

    private static long RequireInt64(
        JsonElement root,
        string name,
        string description)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var result))
        {
            throw new PublicationContractException(
                "publication_control_type",
                description + "." + name + " must be an integer.");
        }

        return result;
    }

    private static bool RequireBoolean(JsonElement root, string name, string description)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw new PublicationContractException(
                "publication_control_type", description + "." + name + " must be a boolean.");
        }
        return value.GetBoolean();
    }

    private static IReadOnlyList<string> RequireStringArray(
        JsonElement root, string name, string description)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new PublicationContractException(
                "publication_control_type", description + "." + name + " must be an array.");
        }
        return value.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.String
                ? item.GetString()!
                : throw new PublicationContractException(
                    "publication_control_type", description + "." + name + " must contain strings."))
            .ToArray();
    }
}

internal sealed record PublishedGeneration(
    string Generation,
    string StagingSchema,
    string CandidateStatus,
    string LogicalContentSha256,
    string DatabaseSha256,
    long DatabaseBytes,
    string GenerationDirectory,
    string DatabasePath,
    string ManifestPath,
    string ActivePointerPath,
    bool ReusedGeneration,
    string CoverageSchema = AggregatorDatabase.CoverageSchema,
    string ControlSchema = GenerationControlDocument.ActiveSchema,
    int ConflictedMetaSkippedCount = 0,
    IReadOnlyList<string>? ConflictedMetaPaths = null,
    bool ConflictedMetaPathsTruncated = false,
    int MetaProjectionOverflowSkippedCount = 0,
    IReadOnlyList<string>? MetaProjectionOverflowPaths = null,
    bool MetaProjectionOverflowPathsTruncated = false);

internal sealed class ImmutableGenerationPublisher
{
    public const int MaximumControlBytes = 64 * 1024;

    private const int CopyBufferBytes = 64 * 1024;
    private const string ManifestFileName = "generation.json";
    private const string MarkerFileName = ".unity-resdb-publication-v1";
    private const string MarkerContent = "unity-resdb-external-generation-v1\n";
    private const string ActiveFileName = "active-generation.json";

    private readonly string ownedRoot;
    private readonly string publicationRoot;
    private readonly string generationsRoot;
    private readonly string stagingRoot;
    private readonly string locksRoot;
    private readonly string activePointerPath;
    private readonly IPublicationFailureInjector failureInjector;
    private readonly InspectionCostDiagnostics? costs;

    public ImmutableGenerationPublisher(
        string ownedRoot,
        string publicationRoot,
        IPublicationFailureInjector? failureInjector = null,
        InspectionCostDiagnostics? costs = null)
    {
        this.ownedRoot = PublicationPath.NormalizeRoot(ownedRoot);
        this.publicationRoot = PublicationPath.RequireUnder(
            this.ownedRoot,
            publicationRoot,
            "publication root");
        generationsRoot = PublicationPath.RequireUnder(
            this.ownedRoot,
            Path.Combine(this.publicationRoot, "generations"),
            "generation root");
        stagingRoot = PublicationPath.RequireUnder(
            this.ownedRoot,
            Path.Combine(this.publicationRoot, "staging"),
            "publication staging root");
        locksRoot = PublicationPath.RequireUnder(
            this.ownedRoot,
            Path.Combine(this.publicationRoot, "locks"),
            "publication lock root");
        activePointerPath = PublicationPath.RequireUnder(
            this.ownedRoot,
            Path.Combine(this.publicationRoot, ActiveFileName),
            "active generation pointer");
        this.failureInjector = failureInjector ?? NoPublicationFailureInjector.Instance;
        this.costs = costs;
    }

    public string ActivePointerPath => activePointerPath;

    internal static void RequireBaseGeneration(string generation)
    {
        if (string.IsNullOrEmpty(generation) || generation.Length > 64 ||
            generation.Any(c => !(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-')))
            throw new InvalidDataException("base_generation_invalid");
    }

    public string PublishFormalBase(FormalBaseSnapshotStore store, string generation, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var logical = store.ValidateForPublication();
        var path = store.DatabasePath;
        store.Dispose();
        var format = ResourceBaseStorageProfile.Formal;
        return PublishBaseCore(path, generation, format, logical, copied =>
        {
            using var reopened = FormalBaseSnapshotStore.OpenReadOnly(copied, cancellationToken);
            if (reopened.ValidateForPublication() != logical) throw new InvalidDataException("formal_base_copy_hash_mismatch");
        }, cancellationToken);
    }

#if RESDB_PROVIDER_VALIDATION_HARNESS
    public string PublishBase(ResourceBaseSnapshotStore store, string generation, CancellationToken cancellationToken = default)
    {
        var candidate = store.ReadSnapshot();
        var logical = store.ComputeHash();
        var path = store.DatabasePath;
        store.Dispose();
        return PublishBaseCore(path, generation, ResourceBaseStorageProfile.Development, logical, copied =>
        {
            using var reopened = ResourceBaseSnapshotStore.OpenReadOnly(copied);
            var result = reopened.ReadSnapshot(candidate.ProjectId, candidate.InstanceId, candidate.ConfigHash);
            if (result.LogicalContentSha256 != logical) throw new InvalidDataException("resource_base_copy_hash_mismatch");
        }, cancellationToken);
    }
#endif

    // Formal and development Base share the existing publisher's ownership,
    // writer lock, durable copy, staging, four fault points and atomic pointer.
    private string PublishBaseCore(string candidatePath, string generation, ResourceBaseStorageProfile format,
        string logicalHash, Action<string> validateCopy, CancellationToken cancellationToken)
    {
        RequireBaseGeneration(generation);
        candidatePath = PublicationPath.RequireUnder(ownedRoot, candidatePath, "validated Base candidate");
        PublicationPath.RequireNoReparsePoints(candidatePath, ownedRoot, "validated Base candidate");
        cancellationToken.ThrowIfCancellationRequested();
        var candidateHash = HashFile(candidatePath, cancellationToken);
        var candidateBytes = new FileInfo(candidatePath).Length;
        foreach (var directory in new[] { publicationRoot, generationsRoot, stagingRoot, locksRoot })
        {
            PublicationPath.RequireNoReparsePoints(directory, ownedRoot, "Base publication directory");
            Directory.CreateDirectory(directory);
            PublicationPath.RequireNoReparsePoints(directory, ownedRoot, "Base publication directory");
        }
        using var writerLock = AcquireWriterLock();
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(activePointerPath))
        {
            PublicationPath.RequireNoReparsePoints(activePointerPath, ownedRoot, "Base active pointer");
            using var active = JsonDocument.Parse(ReadBoundedFile(activePointerPath, "Base active pointer"));
            if (active.RootElement.GetProperty("schema").GetString() != format.ActiveSchema)
                throw new PublicationContractException("publication_base_schema_conflict", "An incompatible active publication already exists.");
        }
        var final = PublicationPath.RequireUnder(generationsRoot, Path.Combine(generationsRoot, generation), "Base generation");
        PublicationPath.RequireNoReparsePoints(final, ownedRoot, "Base generation");
        if (Directory.Exists(final)) throw new PublicationContractException("publication_generation_collision", "Base generation already exists.");
        var stage = PublicationPath.RequireUnder(ownedRoot, Path.Combine(stagingRoot, generation + "." + Guid.NewGuid().ToString("N")), "Base staging generation");
        PublicationPath.RequireNoReparsePoints(stage, ownedRoot, "Base staging generation");
        Directory.CreateDirectory(stage);
        var copied = Path.Combine(stage, GenerationControlDocument.ExpectedDatabaseFile);
        WriteNewDurable(Path.Combine(stage, MarkerFileName), Encoding.ASCII.GetBytes(MarkerContent));
        CopyFileDurable(candidatePath, copied, cancellationToken);
        var fileHash = HashFile(copied, cancellationToken); var bytes = new FileInfo(copied).Length;
        if (fileHash != candidateHash || bytes != candidateBytes) throw new PublicationContractException("publication_copy_validation", "Copied Base file differs.");
        validateCopy(copied);
        object Control(string schema) => new { schema, schema_version = format.SchemaVersion, generation, database_file = "resdb.sqlite",
            database_sha256 = fileHash, database_bytes = bytes, logical_content_sha256 = logicalHash,
            staging_schema = format.StagingSchema, coverage_schema = format.CoverageSchema, scope_kind = format.ScopeKind };
        WriteNewDurable(Path.Combine(stage, ManifestFileName), JsonSerializer.SerializeToUtf8Bytes(Control(format.ManifestSchema)));
        failureInjector.Hit(PublicationFailurePoint.AfterCandidateCopy);
        cancellationToken.ThrowIfCancellationRequested();
        failureInjector.Hit(PublicationFailurePoint.BeforeGenerationCommit);
        cancellationToken.ThrowIfCancellationRequested();
        PublicationPath.RequireNoReparseTree(stage, ownedRoot, "Base staging generation");
        Directory.Move(stage, final);
        failureInjector.Hit(PublicationFailurePoint.AfterGenerationCommit);
        cancellationToken.ThrowIfCancellationRequested();
        CommitBaseActivePointer(Control(format.ActiveSchema), cancellationToken);
        return final;
    }

    private void CommitBaseActivePointer(object active, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var temp = PublicationPath.RequireUnder(ownedRoot, activePointerPath + ".tmp." + Guid.NewGuid().ToString("N"), "Base active pointer temporary file");
        PublicationPath.RequireNoReparsePoints(temp, ownedRoot, "Base active pointer temporary file");
        WriteNewDurable(temp, JsonSerializer.SerializeToUtf8Bytes(active));
        failureInjector.Hit(PublicationFailurePoint.AfterActivePointerTempWrite);
        cancellationToken.ThrowIfCancellationRequested();
        PublicationPath.RequireNoReparsePoints(activePointerPath, ownedRoot, "Base active pointer");
        if (File.Exists(activePointerPath)) File.Replace(temp, activePointerPath, null); else File.Move(temp, activePointerPath);
    }

    public PublishedGeneration Publish(
        AggregatorRunResult candidate,
        string generation,
        CancellationToken cancellationToken = default)
    {
        using var total = costs?.Start("publish", "total");
        ArgumentNullException.ThrowIfNull(candidate);
        GenerationControlDocument.RequireGeneration(generation);
        cancellationToken.ThrowIfCancellationRequested();
        var candidatePath = PublicationPath.RequireUnder(
            ownedRoot,
            candidate.DatabasePath,
            "validated Aggregator candidate");
        PublicationPath.RequireNoReparsePoints(candidatePath, ownedRoot, "Aggregator candidate");
        using var acceptanceTiming = costs?.Start("publish", "candidate_acceptance");
        var inspectedCandidate = AggregatorDatabase.Inspect(candidatePath, costs, "publish.candidate_acceptance.inspect");
        var legacyCandidate = inspectedCandidate.SchemaIdentity == AggregatorDatabase.SchemaIdentity &&
            inspectedCandidate.SchemaVersion == AggregatorDatabase.SchemaVersion &&
            inspectedCandidate.CoverageSchema == AggregatorDatabase.CoverageSchema;
        var scopedCandidate = inspectedCandidate.SchemaIdentity == AggregatorDatabase.ScopedSchemaIdentity &&
            inspectedCandidate.SchemaVersion == AggregatorDatabase.ScopedSchemaVersion &&
            inspectedCandidate.CoverageSchema == AggregatorDatabase.ScopedCoverageSchema &&
            inspectedCandidate.CandidateStatus == "valid_complete";
        var metaCoverageCandidate =
            inspectedCandidate.SchemaIdentity == AggregatorDatabase.MetaCoverageSchemaIdentity &&
            inspectedCandidate.SchemaVersion == AggregatorDatabase.MetaCoverageSchemaVersion &&
            inspectedCandidate.CoverageSchema == AggregatorDatabase.MetaCoverageSchema &&
            inspectedCandidate.CandidateStatus == "valid_complete";
        if ((!legacyCandidate && !scopedCandidate && !metaCoverageCandidate) ||
            inspectedCandidate.LogicalContentSha256 != candidate.Summary.LogicalContentSha256 ||
            inspectedCandidate.CandidateStatus != candidate.Summary.CandidateStatus ||
            inspectedCandidate.CoverageSchema != candidate.Summary.CoverageSchema)
        {
            throw new PublicationContractException(
                "publication_candidate_changed",
                "Aggregator candidate changed after its validated run result was produced.");
        }

        acceptanceTiming?.Complete();
        acceptanceTiming?.Dispose();
        var sourceHash = Measured("publish", "candidate_file_sha", () => HashFile(candidatePath, cancellationToken));
        var sourceBytes = new FileInfo(candidatePath).Length;
        var expected = new GenerationControlDocument(
            metaCoverageCandidate ? GenerationControlDocument.MetaCoverageManifestSchema :
                scopedCandidate ? GenerationControlDocument.ScopedManifestSchema :
                    GenerationControlDocument.ManifestSchema,
            generation,
            GenerationControlDocument.ExpectedDatabaseFile,
            inspectedCandidate.SchemaIdentity,
            AggregatorDatabase.FactSchema,
            inspectedCandidate.CoverageSchema,
            inspectedCandidate.CandidateStatus,
            inspectedCandidate.LogicalContentSha256,
            sourceHash,
            sourceBytes,
            metaCoverageCandidate ? inspectedCandidate.ConflictedMetaSkippedCount : null,
            metaCoverageCandidate ? inspectedCandidate.ConflictedMetaPaths : null,
            metaCoverageCandidate ? inspectedCandidate.ConflictedMetaPathsTruncated : null,
            metaCoverageCandidate ? inspectedCandidate.MetaProjectionOverflowSkippedCount : null,
            metaCoverageCandidate ? inspectedCandidate.MetaProjectionOverflowPaths : null,
            metaCoverageCandidate ? inspectedCandidate.MetaProjectionOverflowPathsTruncated : null)
            .Validate(GenerationControlDocument.ManifestSchema);

        PublicationPath.RequireNoReparsePoints(publicationRoot, ownedRoot, "publication root");
        Directory.CreateDirectory(publicationRoot);
        PublicationPath.RequireNoReparsePoints(publicationRoot, ownedRoot, "publication root");
        PublicationPath.RequireNoReparsePoints(locksRoot, ownedRoot, "publication lock root");
        Directory.CreateDirectory(locksRoot);
        PublicationPath.RequireNoReparsePoints(locksRoot, ownedRoot, "publication lock root");
        using var writerLock = AcquireWriterLock();
        cancellationToken.ThrowIfCancellationRequested();
        var oldActive = ReadActive("publish.old_active_before_publication");
        CleanupStaging();
        CleanupPointerTemps();

        var finalDirectory = GetGenerationDirectory(generation);
        var reused = false;
        string? currentStagingDirectory = null;
        try
        {
            if (Directory.Exists(finalDirectory))
            {
                var existing = ValidateGenerationDirectory(finalDirectory, parent: "publish.existing_candidate_generation");
                if (!GenerationControlDocument.HasSameContent(existing, expected))
                {
                    throw new PublicationContractException(
                        "publication_generation_collision",
                        "An immutable generation ID already exists with different content.");
                }

                reused = true;
            }
            else
            {
                PublicationPath.RequireNoReparsePoints(
                    stagingRoot,
                    ownedRoot,
                    "publication staging root");
                Directory.CreateDirectory(stagingRoot);
                PublicationPath.RequireNoReparsePoints(
                    stagingRoot,
                    ownedRoot,
                    "publication staging root");
                currentStagingDirectory = PublicationPath.RequireUnder(
                    ownedRoot,
                    Path.Combine(stagingRoot, generation + "." + Guid.NewGuid().ToString("N")),
                    "publication staging generation");
                PublicationPath.RequireNoReparsePoints(
                    currentStagingDirectory,
                    ownedRoot,
                    "publication staging generation");
                Directory.CreateDirectory(currentStagingDirectory);
                PublicationPath.RequireNoReparsePoints(
                    currentStagingDirectory,
                    ownedRoot,
                    "publication staging generation");
                WriteNewDurable(
                    Path.Combine(currentStagingDirectory, MarkerFileName),
                    Encoding.ASCII.GetBytes(MarkerContent));
                var stagingDatabase = Path.Combine(
                    currentStagingDirectory,
                    GenerationControlDocument.ExpectedDatabaseFile);
                Measured("publish", "durable_copy", () => CopyFileDurable(candidatePath, stagingDatabase, cancellationToken));
                cancellationToken.ThrowIfCancellationRequested();
                using var copyTiming = costs?.Start("publish", "copy_validation");
                var copied = AggregatorDatabase.Inspect(stagingDatabase, costs, "publish.copy_validation.inspect");
                if (copied.LogicalContentSha256 != expected.LogicalContentSha256 ||
                    copied.CandidateStatus != expected.CandidateStatus ||
                    copied.CoverageSchema != expected.CoverageSchema ||
                    Measured("publish.copy_validation", "file_sha", () => HashFile(stagingDatabase, cancellationToken)) != expected.DatabaseSha256 ||
                    new FileInfo(stagingDatabase).Length != expected.DatabaseBytes)
                {
                    throw new PublicationContractException(
                        "publication_copy_validation",
                        "Copied candidate failed full generation validation.");
                }

                copyTiming?.Complete();
                copyTiming?.Dispose();
                WriteNewDurable(
                    Path.Combine(currentStagingDirectory, ManifestFileName),
                    expected.ToCanonicalBytes());
                failureInjector.Hit(PublicationFailurePoint.AfterCandidateCopy);
                cancellationToken.ThrowIfCancellationRequested();
                ValidateGenerationDirectory(currentStagingDirectory, expected, "publish.staging_directory_validation");
                failureInjector.Hit(PublicationFailurePoint.BeforeGenerationCommit);
                cancellationToken.ThrowIfCancellationRequested();
                PublicationPath.RequireNoReparsePoints(
                    generationsRoot,
                    ownedRoot,
                    "generation root");
                Directory.CreateDirectory(generationsRoot);
                PublicationPath.RequireNoReparsePoints(
                    generationsRoot,
                    ownedRoot,
                    "generation root");
                if (Directory.Exists(finalDirectory))
                {
                    throw new PublicationContractException(
                        "publication_generation_race",
                        "Immutable generation appeared before directory commit.");
                }

                Directory.Move(currentStagingDirectory, finalDirectory);
                currentStagingDirectory = null;
                ValidateGenerationDirectory(finalDirectory, expected, "publish.final_generation_validation");
            }

            failureInjector.Hit(PublicationFailurePoint.AfterGenerationCommit);
            cancellationToken.ThrowIfCancellationRequested();
            var activeBeforeSwitch = ReadActive("publish.old_active_before_switch");
            if (activeBeforeSwitch?.Generation != oldActive?.Generation ||
                activeBeforeSwitch?.LogicalContentSha256 != oldActive?.LogicalContentSha256)
            {
                throw new PublicationContractException(
                    "publication_active_changed",
                    "Active generation changed while the publisher held its project lock.");
            }

            var activeDocument = expected.WithSchema(GenerationControlDocument.ActiveSchema);
            CommitActivePointer(activeDocument, cancellationToken);
            var published = CreatePublishedGeneration(expected, finalDirectory, reused);
            total?.Complete();
            return published;
        }
        catch (Exception exception)
        {
            if (exception is not InjectedPublicationException && currentStagingDirectory != null)
            {
                DeleteOwnedStagingDirectory(currentStagingDirectory);
            }

            throw;
        }
    }

    public PublishedGeneration? ReadActive(string parent = "active_read")
    {
        using var timing = costs?.Start(parent, "total");
        PublicationPath.RequireNoReparsePoints(
            activePointerPath,
            ownedRoot,
            "active generation pointer");
        if (!File.Exists(activePointerPath))
        {
            timing?.Complete();
            return null;
        }

        var pointer = GenerationControlDocument.Parse(
            ReadBoundedFile(activePointerPath, "active generation pointer"),
            GenerationControlDocument.ActiveSchema,
            "active generation pointer");
        var finalDirectory = GetGenerationDirectory(pointer.Generation);
        var manifest = ValidateGenerationDirectory(finalDirectory, parent: parent + ".old_active_generation");
        if (!GenerationControlDocument.HasSameContent(
                manifest,
                pointer.WithSchema(GenerationControlDocument.ManifestSchema)))
        {
            throw new PublicationContractException(
                "publication_pointer_manifest_mismatch",
                "Active pointer and immutable generation manifest differ.");
        }

        var active = CreatePublishedGeneration(manifest, finalDirectory, reused: true);
        timing?.Complete();
        return active;
    }

    public GenerationControlDocument? ObserveActiveControl()
    {
        PublicationPath.RequireNoReparsePoints(
            activePointerPath,
            ownedRoot,
            "active generation pointer");
        return !File.Exists(activePointerPath)
            ? null
            : GenerationControlDocument.Parse(
                ReadBoundedFile(activePointerPath, "active generation pointer"),
                GenerationControlDocument.ActiveSchema,
                "active generation pointer");
    }

    public PublishedGeneration? ReadActiveForQuery(
        CancellationToken cancellationToken = default)
    {
        using var timing = costs?.Start("query_entry", "total");
        cancellationToken.ThrowIfCancellationRequested();
        var pointer = ObserveActiveControl();
        if (pointer == null)
        {
            timing?.Complete();
            return null;
        }

        var finalDirectory = GetGenerationDirectory(pointer.Generation);
        var manifest = ValidateGenerationDirectoryForQuery(finalDirectory, cancellationToken);
        if (!GenerationControlDocument.HasSameContent(
                manifest,
                pointer.WithSchema(GenerationControlDocument.ManifestSchema)))
        {
            throw new PublicationContractException(
                "publication_pointer_manifest_mismatch",
                "Active pointer and immutable generation manifest differ.");
        }

        var active = CreatePublishedGeneration(manifest, finalDirectory, reused: true);
        timing?.Complete();
        return active;
    }

    private PublishedGeneration CreatePublishedGeneration(
        GenerationControlDocument manifest,
        string finalDirectory,
        bool reused)
    {
        return new PublishedGeneration(
            manifest.Generation,
            manifest.StagingSchema,
            manifest.CandidateStatus,
            manifest.LogicalContentSha256,
            manifest.DatabaseSha256,
            manifest.DatabaseBytes,
            finalDirectory,
            Path.Combine(finalDirectory, GenerationControlDocument.ExpectedDatabaseFile),
            Path.Combine(finalDirectory, ManifestFileName),
            activePointerPath,
            reused,
            manifest.CoverageSchema,
            manifest.WithSchema(GenerationControlDocument.ActiveSchema).Schema,
            manifest.ConflictedMetaSkippedCount ?? 0,
            manifest.ConflictedMetaPaths,
            manifest.ConflictedMetaPathsTruncated ?? false,
            manifest.MetaProjectionOverflowSkippedCount ?? 0,
            manifest.MetaProjectionOverflowPaths,
            manifest.MetaProjectionOverflowPathsTruncated ?? false);
    }

    private GenerationControlDocument ValidateGenerationDirectory(
        string directory,
        GenerationControlDocument? expected = null,
        string parent = "generation_validation")
    {
        using var timing = costs?.Start(parent, "total");
        var safeDirectory = PublicationPath.RequireUnder(
            ownedRoot,
            directory,
            "immutable generation");
        PublicationPath.RequireNoReparseTree(safeDirectory, ownedRoot, "immutable generation");
        if (!Directory.Exists(safeDirectory))
        {
            throw new PublicationContractException(
                "publication_generation_missing",
                "Immutable generation directory is missing.");
        }

        var entries = Directory.EnumerateFileSystemEntries(safeDirectory)
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var expectedEntries = new[]
        {
            MarkerFileName,
            ManifestFileName,
            GenerationControlDocument.ExpectedDatabaseFile
        }.Order(StringComparer.Ordinal).ToArray();
        if (!entries.SequenceEqual(expectedEntries, StringComparer.Ordinal))
        {
            throw new PublicationContractException(
                "publication_generation_shape",
                "Immutable generation directory contains unexpected entries.");
        }

        var markerPath = Path.Combine(safeDirectory, MarkerFileName);
        if (Encoding.ASCII.GetString(ReadBoundedFile(markerPath, "generation marker")) != MarkerContent)
        {
            throw new PublicationContractException(
                "publication_generation_marker",
                "Immutable generation ownership marker is invalid.");
        }

        var manifestPath = Path.Combine(safeDirectory, ManifestFileName);
        var manifest = GenerationControlDocument.Parse(
            ReadBoundedFile(manifestPath, "generation manifest"),
            GenerationControlDocument.ManifestSchema,
            "generation manifest");
        if (expected != null &&
            !GenerationControlDocument.HasSameContent(manifest, expected))
        {
            throw new PublicationContractException(
                "publication_manifest_mismatch",
                "Immutable generation manifest differs from the candidate descriptor.");
        }

        var databasePath = Path.Combine(safeDirectory, manifest.DatabaseFile);
        var databaseBytes = new FileInfo(databasePath).Length;
        var databaseHash = Measured(parent, "file_sha", () => HashFile(databasePath));
        var database = AggregatorDatabase.Inspect(databasePath, costs, parent + ".inspect");
        if (databaseBytes != manifest.DatabaseBytes ||
            databaseHash != manifest.DatabaseSha256 ||
            database.SchemaIdentity != manifest.StagingSchema ||
            database.LogicalContentSha256 != manifest.LogicalContentSha256 ||
            database.CandidateStatus != manifest.CandidateStatus ||
            database.CoverageSchema != manifest.CoverageSchema)
        {
            throw new PublicationContractException(
                "publication_generation_invalid",
                "Immutable generation database does not match its manifest.");
        }

        timing?.Complete();
        return manifest;
    }

    private GenerationControlDocument ValidateGenerationDirectoryForQuery(
        string directory,
        CancellationToken cancellationToken)
    {
        using var timing = costs?.Start("query_entry", "directory_validation");
        cancellationToken.ThrowIfCancellationRequested();
        var safeDirectory = PublicationPath.RequireUnder(
            ownedRoot,
            directory,
            "immutable query generation");
        PublicationPath.RequireNoReparseTree(
            safeDirectory,
            ownedRoot,
            "immutable query generation");
        if (!Directory.Exists(safeDirectory))
        {
            throw new PublicationContractException(
                "publication_generation_missing",
                "Immutable generation directory is missing.");
        }

        var entries = Directory.EnumerateFileSystemEntries(safeDirectory)
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var expectedEntries = new[]
        {
            MarkerFileName,
            ManifestFileName,
            GenerationControlDocument.ExpectedDatabaseFile
        }.Order(StringComparer.Ordinal).ToArray();
        if (!entries.SequenceEqual(expectedEntries, StringComparer.Ordinal))
        {
            throw new PublicationContractException(
                "publication_generation_shape",
                "Immutable generation directory contains unexpected entries.");
        }

        var markerPath = Path.Combine(safeDirectory, MarkerFileName);
        if (Encoding.ASCII.GetString(ReadBoundedFile(markerPath, "generation marker")) !=
            MarkerContent)
        {
            throw new PublicationContractException(
                "publication_generation_marker",
                "Immutable generation ownership marker is invalid.");
        }

        var manifest = GenerationControlDocument.Parse(
            ReadBoundedFile(
                Path.Combine(safeDirectory, ManifestFileName),
                "generation manifest"),
            GenerationControlDocument.ManifestSchema,
            "generation manifest");
        var databasePath = Path.Combine(safeDirectory, manifest.DatabaseFile);
        cancellationToken.ThrowIfCancellationRequested();
        if (new FileInfo(databasePath).Length != manifest.DatabaseBytes ||
            Measured("query_entry.directory_validation", "file_sha", () => HashFile(databasePath, cancellationToken)) != manifest.DatabaseSha256)
        {
            throw new PublicationContractException(
                "publication_database_identity",
                "Immutable generation database does not match its manifest.");
        }

        var database = AggregatorDatabase.ValidatePublishedForQuery(
            databasePath,
            cancellationToken, costs, "query_entry.directory_validation");
        if (database.SchemaIdentity != manifest.StagingSchema ||
            database.CandidateStatus != manifest.CandidateStatus ||
            database.CoverageSchema != manifest.CoverageSchema)
        {
            throw new PublicationContractException(
                "publication_database_status",
                "Immutable generation database status does not match its manifest.");
        }

        timing?.Complete();
        return manifest;
    }

    private T Measured<T>(string parent, string stage, Func<T> action) =>
        costs == null ? action() : costs.Measure(parent, stage, action);

    private void Measured(string parent, string stage, Action action)
    {
        if (costs == null) action();
        else costs.Measure(parent, stage, action);
    }

    private void CommitActivePointer(
        GenerationControlDocument active,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = active.ToCanonicalBytes();
        var tempPath = PublicationPath.RequireUnder(
            ownedRoot,
            Path.Combine(
                publicationRoot,
                ActiveFileName + ".tmp." + Guid.NewGuid().ToString("N")),
            "active pointer temporary file");
        PublicationPath.RequireNoReparsePoints(
            tempPath,
            ownedRoot,
            "active pointer temporary file");
        WriteNewDurable(tempPath, bytes);
        PublicationPath.RequireNoReparsePoints(
            tempPath,
            ownedRoot,
            "active pointer temporary file");
        failureInjector.Hit(PublicationFailurePoint.AfterActivePointerTempWrite);
        cancellationToken.ThrowIfCancellationRequested();
        PublicationPath.RequireNoReparsePoints(
            activePointerPath,
            ownedRoot,
            "active generation pointer");
        if (File.Exists(activePointerPath))
        {
            File.Replace(tempPath, activePointerPath, null);
        }
        else
        {
            File.Move(tempPath, activePointerPath);
        }
    }

    private FileStream AcquireWriterLock()
    {
        var lockPath = PublicationPath.RequireUnder(
            ownedRoot,
            Path.Combine(locksRoot, "publisher.lock"),
            "publication writer lock");
        PublicationPath.RequireNoReparsePoints(lockPath, ownedRoot, "publication writer lock");
        try
        {
            return new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                1,
                FileOptions.WriteThrough);
        }
        catch (IOException exception)
        {
            throw new PublicationContractException(
                "publication_writer_locked",
                "Another publisher owns this project publication root: " + exception.Message);
        }
    }

    private string GetGenerationDirectory(string generation)
    {
        GenerationControlDocument.RequireGeneration(generation);
        return PublicationPath.RequireUnder(
            ownedRoot,
            Path.Combine(generationsRoot, generation),
            "immutable generation directory");
    }

    private void CleanupStaging()
    {
        if (!Directory.Exists(stagingRoot))
        {
            return;
        }

        PublicationPath.RequireNoReparseTree(stagingRoot, ownedRoot, "publication staging root");
        foreach (var entry in Directory.EnumerateFileSystemEntries(stagingRoot))
        {
            if (!Directory.Exists(entry) || !IsStagingDirectoryName(Path.GetFileName(entry)))
            {
                throw new PublicationContractException(
                    "publication_staging_shape",
                    "Publication staging root contains an unowned entry.");
            }

            DeleteOwnedStagingDirectory(entry);
        }
    }

    private void CleanupPointerTemps()
    {
        if (!Directory.Exists(publicationRoot))
        {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(
                     publicationRoot,
                     ActiveFileName + ".tmp.*",
                     SearchOption.TopDirectoryOnly))
        {
            var suffix = Path.GetFileName(path)[(ActiveFileName.Length + 5)..];
            if (suffix.Length != 32 || suffix.Any(value => !Uri.IsHexDigit(value)))
            {
                throw new PublicationContractException(
                    "publication_pointer_temp_shape",
                    "Active pointer temporary file name is not owned by this publisher.");
            }

            PublicationPath.RequireNoReparsePoints(path, ownedRoot, "active pointer temporary file");
            File.Delete(path);
        }
    }

    private void DeleteOwnedStagingDirectory(string directory)
    {
        var safeDirectory = PublicationPath.RequireUnder(
            ownedRoot,
            directory,
            "owned publication staging directory");
        PublicationPath.RequireNoReparseTree(
            safeDirectory,
            ownedRoot,
            "owned publication staging directory");
        var markerPath = Path.Combine(safeDirectory, MarkerFileName);
        if (!File.Exists(markerPath) ||
            Encoding.ASCII.GetString(ReadBoundedFile(markerPath, "staging marker")) != MarkerContent)
        {
            throw new PublicationContractException(
                "publication_staging_marker",
                "Refusing to delete a staging directory without the exact ownership marker.");
        }

        Directory.Delete(safeDirectory, recursive: true);
    }

    private static bool IsStagingDirectoryName(string? value)
    {
        if (value == null || value.Length != 69 || value[36] != '.')
        {
            return false;
        }

        try
        {
            GenerationControlDocument.RequireGeneration(value[..36]);
            return value[37..].All(Uri.IsHexDigit);
        }
        catch (PublicationContractException)
        {
            return false;
        }
    }

    private static byte[] ReadBoundedFile(string path, string description)
    {
        FileStream stream;
        try
        {
            stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                4096,
                FileOptions.SequentialScan);
        }
        catch (FileNotFoundException)
        {
            throw new PublicationContractException(
                "publication_control_size",
                description + " is missing, empty, or oversized.");
        }
        catch (DirectoryNotFoundException)
        {
            throw new PublicationContractException(
                "publication_control_size",
                description + " is missing, empty, or oversized.");
        }

        using (stream)
        {
            var length = stream.Length;
            if (length < 1 || length > MaximumControlBytes)
            {
                throw new PublicationContractException(
                    "publication_control_size",
                    description + " is missing, empty, or oversized.");
            }

            var bytes = new byte[(int)length];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1)
            {
                throw new PublicationContractException(
                    "publication_control_size",
                    description + " grew beyond its validated bounded length while being read.");
            }

            return bytes;
        }
    }

    private static void WriteNewDurable(string path, byte[] bytes)
    {
        var parent = Path.GetDirectoryName(path) ?? throw new InvalidDataException(
            "Generated file has no parent directory.");
        if (!Directory.Exists(parent))
        {
            throw new PublicationContractException(
                "publication_parent_missing",
                "Generated publication file has no existing owned parent directory.");
        }

        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            4096,
            FileOptions.WriteThrough);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private void CopyFileDurable(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        using var source = new FileStream(
            sourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            CopyBufferBytes,
            FileOptions.SequentialScan);
        using var destination = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            CopyBufferBytes,
            FileOptions.SequentialScan | FileOptions.WriteThrough);
        var buffer = new byte[CopyBufferBytes];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            destination.Write(buffer, 0, read);
            (failureInjector as IPublicationCopyObserver)?.CopiedBlock(read);
        }

        cancellationToken.ThrowIfCancellationRequested();
        destination.Flush(flushToDisk: true);
    }

    private static string HashFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            CopyBufferBytes,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string HashFile(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            CopyBufferBytes,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = SHA256.HashDataAsync(stream, cancellationToken)
            .GetAwaiter()
            .GetResult();
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

internal static class PublicationPath
{
    public static string NormalizeRoot(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Path.GetFullPath(path).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
    }

    public static string RequireUnder(string root, string path, string description)
    {
        var normalizedRoot = NormalizeRoot(root);
        var normalizedPath = Path.GetFullPath(path).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        if (!normalizedPath.StartsWith(
                normalizedRoot + Path.DirectorySeparatorChar,
                PathComparison))
        {
            throw new PublicationContractException(
                "publication_path_escape",
                description + " escapes the owned POC root.");
        }

        return normalizedPath;
    }

    public static void RequireNoReparsePoints(
        string path,
        string boundaryRoot,
        string description)
    {
        var root = NormalizeRoot(boundaryRoot);
        var fullPath = Path.GetFullPath(path).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        if (!string.Equals(fullPath, root, PathComparison) &&
            !fullPath.StartsWith(root + Path.DirectorySeparatorChar, PathComparison))
        {
            throw new PublicationContractException(
                "publication_path_escape",
                description + " escapes the owned POC root.");
        }

        var relative = fullPath[root.Length..].TrimStart(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        var current = root;
        RequireNotReparsePoint(current, description);
        foreach (var segment in relative.Split(
                     new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            RequireNotReparsePoint(current, description);
        }
    }

    public static void RequireNoReparseTree(
        string path,
        string boundaryRoot,
        string description)
    {
        RequireNoReparsePoints(path, boundaryRoot, description);
        if (!Directory.Exists(path))
        {
            return;
        }

        var pending = new Stack<string>();
        pending.Push(path);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            RequireNotReparsePoint(current, description);
            foreach (var entry in Directory.EnumerateFileSystemEntries(current))
            {
                RequireNotReparsePoint(entry, description);
                if (Directory.Exists(entry))
                {
                    pending.Push(entry);
                }
            }
        }
    }

    private static void RequireNotReparsePoint(string path, string description)
    {
        if ((File.Exists(path) || Directory.Exists(path)) &&
            (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new PublicationContractException(
                "publication_reparse_point",
                description + " crosses a symbolic link or junction.");
        }
    }

    private static StringComparison PathComparison =>
        Path.DirectorySeparatorChar == '\\'
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
}
