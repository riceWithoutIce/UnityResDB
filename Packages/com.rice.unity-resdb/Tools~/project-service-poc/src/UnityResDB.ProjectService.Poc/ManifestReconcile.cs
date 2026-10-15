using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal enum ManifestRootKind
{
    Assets,
    EmbeddedPackage,
    LocalPackage,
    RegistryPackage
}

internal enum ManifestRecordState
{
    Indexed,
    MissingMeta,
    OrphanMeta,
    InvalidMeta
}

internal sealed record ManifestFileFingerprint(
    long Length,
    long LastWriteUtcTicks,
    string? StableFileIdentity);

internal sealed record ManifestExternalObjectProjection(
    string TargetGuid,
    long? TargetFileId,
    int? SerializedType,
    string? FirstType,
    string? FirstAssembly,
    string? FirstName,
    long SourceLine,
    long SourceColumn);

internal sealed record ManifestMetaProjection(
    string Guid,
    string Sha256,
    long Length,
    IReadOnlyList<ManifestExternalObjectProjection> ExternalObjects,
    string? StrongIdentitySha256 = null)
{
    public const int MaximumExternalObjects = 1024;
    public const int MaximumProjectionBytes = 1024 * 1024;
    public const int MaximumFieldUtf8Bytes = 16 * 1024;

    public ManifestMetaProjection Validate()
    {
        if (Guid.Length != 32 || Guid.Any(value => !char.IsAsciiHexDigitLower(value)) ||
            Sha256.Length != 64 || Sha256.Any(value => !char.IsAsciiHexDigitLower(value)) ||
            Length < 0 || Length > 4 * 1024 * 1024 ||
            (StrongIdentitySha256 != null && (StrongIdentitySha256.Length != 64 ||
                StrongIdentitySha256.Any(value => !char.IsAsciiHexDigitLower(value)))) ||
            ExternalObjects == null)
        {
            throw new ProjectServiceContractException(
                "meta_projection_invalid",
                "Manifest .meta projection exceeds its bounded identity shape.");
        }

        if (ExternalObjects.Count > MaximumExternalObjects)
        {
            throw new ProjectServiceContractException(
                "meta_projection_overflow",
                "Manifest .meta external-object projection exceeded its bounded edge limit.");
        }

        // Six bytes per UTF-8 byte conservatively covers JSON escaping; fixed
        // overhead includes field names, separators and numeric slots.
        long bytes = 1024;
        foreach (var edge in ExternalObjects)
        {
            ArgumentNullException.ThrowIfNull(edge);
            if (edge.TargetGuid.Length != 32 ||
                edge.TargetGuid.Any(value => !char.IsAsciiHexDigitLower(value)) ||
                edge.SourceLine < 0 || edge.SourceColumn < 0)
            {
                throw new ProjectServiceContractException(
                    "meta_projection_invalid",
                    "Manifest .meta external-object projection contains an invalid edge.");
            }

            var fields = new[] { edge.FirstType, edge.FirstAssembly, edge.FirstName };
            var fieldBytes = fields.Select(value => value == null ? 0 : Encoding.UTF8.GetByteCount(value)).ToArray();
            if (fieldBytes.Any(value => value > MaximumFieldUtf8Bytes))
                throw new ProjectServiceContractException("meta_projection_overflow",
                    "A Manifest projection string exceeded its bounded UTF-8 field limit.");
            bytes = checked(bytes + (Encoding.UTF8.GetByteCount(edge.TargetGuid) + fieldBytes.Sum()) * 6L + 512);
            if (bytes > MaximumProjectionBytes)
            {
                throw new ProjectServiceContractException(
                    "meta_projection_overflow",
                    "Manifest .meta external-object projection exceeded its bounded byte limit.");
            }
        }

        return this;
    }
}

internal sealed record ManifestRootStamp(
    string LogicalRoot,
    ManifestRootKind Kind,
    string ResolutionToken);

internal sealed record ManifestScopeDescriptor(
    string SettingsHash,
    IReadOnlyList<ManifestRootStamp> Roots);

internal sealed record ManifestRecord(
    string LogicalPath,
    string ScopeRoot,
    string? Guid,
    string ResourceClass,
    ManifestRecordState State,
    ManifestFileFingerprint? SourceFingerprint,
    ManifestFileFingerprint? MetaFingerprint,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FailureCode = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    ManifestMetaProjection? MetaProjection = null);

internal sealed record ManifestIdentityRecord(string Guid, string LogicalPath);

internal sealed record ManifestBuildMetrics(
    int MaximumChunkRecordsObserved,
    int MaximumMergeReadersObserved,
    int InitialRunCount,
    int MergePasses);

internal sealed record ReconcileManifestDescriptor(
    string Schema,
    ManifestScopeDescriptor Scope,
    long RecordCount,
    long IndexedRecordCount,
    long RecordsBytes,
    string RecordsSha256,
    long IdentityBytes,
    string IdentitySha256,
    ManifestBuildMetrics BuildMetrics);

internal sealed record ReconcileManifestSnapshot(
    string Root,
    string DescriptorPath,
    string RecordsPath,
    string IdentityPath,
    ReconcileManifestDescriptor Descriptor);

internal sealed record ManifestStoreOptions(ExternalSortOptions Sort)
{
    public const int MaximumDescriptorBytes = 1024 * 1024;
}

internal static class ManifestInvariant
{
    public const string Schema = "resdb-reconcile-manifest-v1";

    public static readonly IComparer<ManifestRecord> PathComparer =
        Comparer<ManifestRecord>.Create((left, right) => CompareLogicalPath(
            left.LogicalPath,
            right.LogicalPath));

    public static readonly IComparer<ManifestIdentityRecord> IdentityComparer =
        Comparer<ManifestIdentityRecord>.Create((left, right) =>
        {
            var guid = string.CompareOrdinal(left.Guid, right.Guid);
            return guid != 0
                ? guid
                : CompareLogicalPath(left.LogicalPath, right.LogicalPath);
        });

    public static ManifestScopeDescriptor NormalizeScope(ManifestScopeDescriptor scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        RequireLowerHex(scope.SettingsHash, 64, "manifest_settings_hash_invalid");
        if (scope.Roots == null || scope.Roots.Count == 0 || scope.Roots.Count > 256)
        {
            throw new ProjectServiceContractException(
                "manifest_scope_root_count_invalid",
                "Manifest scope requires between 1 and 256 roots.");
        }

        var roots = scope.Roots
            .Select(root =>
            {
                ArgumentNullException.ThrowIfNull(root);
                var logicalRoot = LogicalPath.NormalizeRoot(root.LogicalRoot);
                if (root.Kind == ManifestRootKind.Assets &&
                    !logicalRoot.StartsWith("Assets", StringComparison.Ordinal))
                {
                    throw new ProjectServiceContractException(
                        "manifest_scope_root_kind_invalid",
                        "Assets roots must use an Assets logical path.");
                }

                if (root.Kind != ManifestRootKind.Assets &&
                    !logicalRoot.StartsWith("Packages/", StringComparison.Ordinal))
                {
                    throw new ProjectServiceContractException(
                        "manifest_scope_root_kind_invalid",
                        "Package roots must use a Packages logical path.");
                }

                RequireLowerHex(
                    root.ResolutionToken,
                    64,
                    "manifest_scope_resolution_token_invalid");
                return root with { LogicalRoot = logicalRoot };
            })
            .OrderBy(root => root.LogicalRoot, ManifestLogicalPathComparer.Instance)
            .ToArray();
        for (var index = 1; index < roots.Length; index++)
        {
            for (var previous = 0; previous < index; previous++)
            {
                if (PathsEqual(roots[previous].LogicalRoot, roots[index].LogicalRoot) ||
                    IsUnder(roots[index].LogicalRoot, roots[previous].LogicalRoot))
                {
                    throw new ProjectServiceContractException(
                        "manifest_scope_roots_overlap",
                        "Manifest scope roots must be non-overlapping.");
                }
            }
        }

        return new ManifestScopeDescriptor(scope.SettingsHash, roots);
    }

    public static void ValidateRecord(ManifestRecord record, ManifestScopeDescriptor scope)
    {
        ArgumentNullException.ThrowIfNull(record);
        var logicalPath = NormalizeResourcePath(record.LogicalPath);
        var scopeRoot = LogicalPath.NormalizeRoot(record.ScopeRoot);
        if (!string.Equals(logicalPath, record.LogicalPath, StringComparison.Ordinal) ||
            !string.Equals(scopeRoot, record.ScopeRoot, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "manifest_record_path_noncanonical",
                "Manifest record paths must already be canonical.");
        }

        if (!IsUnder(logicalPath, scopeRoot) ||
            !scope.Roots.Any(root => PathsEqual(root.LogicalRoot, scopeRoot)))
        {
            throw new ProjectServiceContractException(
                "manifest_record_outside_scope",
                $"Manifest record is outside its declared scope root: {logicalPath}");
        }

        if (!IsResourceClass(record.ResourceClass))
        {
            throw new ProjectServiceContractException(
                "manifest_resource_class_invalid",
                "Manifest resource class must use lower snake-case ASCII.");
        }

        ValidateFingerprint(record.SourceFingerprint);
        ValidateFingerprint(record.MetaFingerprint);
        switch (record.State)
        {
            case ManifestRecordState.Indexed:
                RequireLowerHex(record.Guid, 32, "manifest_guid_invalid");
                Require(record.SourceFingerprint != null && record.MetaFingerprint != null &&
                    record.FailureCode == null,
                    "manifest_indexed_pair_incomplete",
                    "Indexed records require source/meta fingerprints and no failure code.");
                if (record.MetaProjection != null)
                {
                    var metaFingerprint = record.MetaFingerprint ?? throw new ProjectServiceContractException(
                        "manifest_indexed_pair_incomplete",
                        "Indexed projection requires its accepted meta fingerprint.");
                    record.MetaProjection.Validate();
                    Require(string.Equals(record.MetaProjection.Guid, record.Guid,
                            StringComparison.Ordinal),
                        "manifest_projection_guid_mismatch",
                        "Indexed projection GUID must match the record GUID.");
                    Require(record.MetaProjection.Length == metaFingerprint.Length,
                        "manifest_projection_length_mismatch",
                        "Indexed projection length must match the meta fingerprint.");
                }
                break;
            case ManifestRecordState.MissingMeta:
                Require(record.Guid == null &&
                    record.SourceFingerprint != null &&
                    record.MetaFingerprint == null &&
                    record.FailureCode == null,
                    "manifest_missing_meta_shape_invalid",
                    "missing_meta requires source-only evidence and no GUID.");
                Require(record.MetaProjection == null,
                    "manifest_missing_meta_projection_invalid",
                    "missing_meta records cannot carry a projection.");
                break;
            case ManifestRecordState.OrphanMeta:
                if (record.Guid != null)
                {
                    RequireLowerHex(record.Guid, 32, "manifest_guid_invalid");
                }

                Require(record.SourceFingerprint == null && record.MetaFingerprint != null &&
                    record.FailureCode == null,
                    "manifest_orphan_meta_shape_invalid",
                    "orphan_meta requires meta-only evidence.");
                break;
            case ManifestRecordState.InvalidMeta:
                Require(record.Guid == null && record.MetaFingerprint != null &&
                    IsSymbol(record.FailureCode),
                    "manifest_invalid_meta_shape_invalid",
                    "invalid_meta requires a meta fingerprint, no GUID, and a failure code.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(record.State));
        }
    }

    public static string NormalizeResourcePath(string value)
    {
        var normalized = LogicalPath.NormalizeRelative(value);
        if (normalized.Length > 4096 ||
            normalized.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
            !(normalized.StartsWith("Assets/", StringComparison.Ordinal) ||
              normalized.StartsWith("Packages/", StringComparison.Ordinal)))
        {
            throw new ProjectServiceContractException(
                "manifest_resource_path_invalid",
                "Manifest resource paths must be bounded Assets or Packages paths without .meta.");
        }

        return normalized;
    }

    public static bool ScopeContains(ManifestScopeDescriptor scope, string logicalPath)
    {
        return scope.Roots.Any(root => IsUnder(logicalPath, root.LogicalRoot));
    }

    public static bool ScopeContainsSelector(
        ManifestScopeDescriptor scope,
        string logicalPath)
    {
        return scope.Roots.Any(root => IsUnderOrEqual(logicalPath, root.LogicalRoot));
    }

    public static bool IsUnder(string path, string root)
    {
        return path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsUnderOrEqual(string path, string root)
    {
        return PathsEqual(path, root) || IsUnder(path, root);
    }

    public static bool PathsEqual(string left, string right)
    {
        return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }

    public static int CompareLogicalPath(string left, string right)
    {
        var insensitive = StringComparer.OrdinalIgnoreCase.Compare(left, right);
        return insensitive != 0 ? insensitive : string.CompareOrdinal(left, right);
    }

    public static string ComputeScopeHash(ManifestScopeDescriptor scope)
    {
        var normalized = NormalizeScope(scope);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            normalized,
            ProjectServiceJson.CanonicalOptions);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static void ValidateUniquePath(ManifestRecord previous, ManifestRecord current)
    {
        if (PathsEqual(previous.LogicalPath, current.LogicalPath))
        {
            throw new ProjectServiceContractException(
                "manifest_duplicate_path",
                $"Manifest contains duplicate logical path: {current.LogicalPath}");
        }
    }

    public static void ValidateUniqueGuid(
        ManifestIdentityRecord previous,
        ManifestIdentityRecord current)
    {
        if (string.Equals(previous.Guid, current.Guid, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "manifest_duplicate_guid",
                $"Manifest contains duplicate active GUID: {current.Guid}");
        }
    }

    private static void ValidateFingerprint(ManifestFileFingerprint? fingerprint)
    {
        if (fingerprint == null)
        {
            return;
        }

        if (fingerprint.Length < 0 || fingerprint.LastWriteUtcTicks <= 0 ||
            (fingerprint.StableFileIdentity != null &&
             (fingerprint.StableFileIdentity.Length is < 1 or > 128 ||
              fingerprint.StableFileIdentity.Any(character => character > 0x7f))))
        {
            throw new ProjectServiceContractException(
                "manifest_fingerprint_invalid",
                "Manifest file fingerprint is outside its compact bounds.");
        }
    }

    private static bool IsResourceClass(string value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            value.Length <= 32 &&
            value.All(character =>
                character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
    }

    private static bool IsSymbol(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            value.Length <= 128 &&
            value[0] is >= 'a' and <= 'z' &&
            value.All(character =>
                character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
    }

    private static void RequireLowerHex(string? value, int length, string code)
    {
        if (value == null || value.Length != length ||
            value.Any(character =>
                !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            throw new ProjectServiceContractException(
                code,
                $"Expected {length} lower-case hexadecimal characters.");
        }
    }

    private static void Require(bool condition, string code, string message)
    {
        if (!condition)
        {
            throw new ProjectServiceContractException(code, message);
        }
    }

    private sealed class ManifestLogicalPathComparer : IComparer<string>
    {
        public static readonly ManifestLogicalPathComparer Instance = new();

        public int Compare(string? left, string? right)
        {
            return CompareLogicalPath(left ?? string.Empty, right ?? string.Empty);
        }
    }
}

internal static class ReconcileManifestStore
{
    public static ReconcileManifestSnapshot Publish(
        ProjectServicePaths projectPaths,
        string snapshotRoot,
        ManifestScopeDescriptor scope,
        IEnumerable<ManifestRecord> records,
        ManifestStoreOptions options,
        ManifestPreparationMeasurement? preparation = null)
    {
        using var preparationScope = preparation?.Begin();
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotRoot);
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(options);
        projectPaths.AssertOwned(snapshotRoot);
        var normalizedScope = ManifestInvariant.NormalizeScope(scope);
        if (Directory.Exists(snapshotRoot) &&
            Directory.EnumerateFileSystemEntries(snapshotRoot).Any())
        {
            throw new ProjectServiceContractException(
                "manifest_snapshot_root_not_empty",
                $"Manifest snapshot root is not empty: {snapshotRoot}");
        }

        Directory.CreateDirectory(snapshotRoot);
        var recordsPath = Path.Combine(snapshotRoot, "records-by-path.jsonl");
        var pathMetrics = BoundedExternalJsonlSorter.Sort(
            preparation?.Observe(records) ?? records,
            recordsPath,
            Path.Combine(snapshotRoot, "path-sort"),
            options.Sort,
            ManifestInvariant.PathComparer,
            record => ManifestInvariant.ValidateRecord(record, normalizedScope),
            ManifestInvariant.ValidateUniquePath);

        var identityPath = Path.Combine(snapshotRoot, "identity-by-guid.jsonl");
        var identityMetrics = BoundedExternalJsonlSorter.Sort(
            EnumerateIdentities(recordsPath, options.Sort.MaximumRecordBytes),
            identityPath,
            Path.Combine(snapshotRoot, "identity-sort"),
            options.Sort,
            ManifestInvariant.IdentityComparer,
            ValidateIdentity,
            ManifestInvariant.ValidateUniqueGuid);
        var recordsBytes = new FileInfo(recordsPath).Length;
        var identityBytes = new FileInfo(identityPath).Length;
        var descriptor = new ReconcileManifestDescriptor(
            ManifestInvariant.Schema,
            normalizedScope,
            pathMetrics.InputRecords,
            identityMetrics.InputRecords,
            recordsBytes,
            BoundedExternalJsonlSorter.ComputeSha256(recordsPath),
            identityBytes,
            BoundedExternalJsonlSorter.ComputeSha256(identityPath),
            new ManifestBuildMetrics(
                Math.Max(
                    pathMetrics.MaximumChunkRecordsObserved,
                    identityMetrics.MaximumChunkRecordsObserved),
                Math.Max(
                    pathMetrics.MaximumMergeReadersObserved,
                    identityMetrics.MaximumMergeReadersObserved),
                pathMetrics.InitialRunCount + identityMetrics.InitialRunCount,
                pathMetrics.MergePasses + identityMetrics.MergePasses));
        var descriptorPath = Path.Combine(snapshotRoot, "manifest.json");
        WriteDescriptor(descriptorPath, descriptor);
        preparation?.BeginReadback();
        var snapshot = Open(projectPaths, descriptorPath, options);
        preparation?.Complete();
        return snapshot;
    }

    public static ReconcileManifestSnapshot Open(
        ProjectServicePaths projectPaths,
        string descriptorPath,
        ManifestStoreOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(descriptorPath);
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(options);
        projectPaths.AssertOwned(descriptorPath);
        var descriptorInfo = new FileInfo(descriptorPath);
        if (!descriptorInfo.Exists ||
            descriptorInfo.Length is <= 0 or > ManifestStoreOptions.MaximumDescriptorBytes)
        {
            throw new ProjectServiceContractException(
                "manifest_descriptor_size_invalid",
                "Manifest descriptor is missing, empty, or exceeds its hard limit.");
        }

        ReconcileManifestDescriptor descriptor;
        try
        {
            var bytes = File.ReadAllBytes(descriptorPath);
            descriptor = JsonSerializer.Deserialize<ReconcileManifestDescriptor>(
                bytes,
                ProjectServiceJson.CanonicalOptions) ?? throw new JsonException(
                    "Manifest descriptor deserialized as null.");
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "manifest_descriptor_invalid",
                "Manifest descriptor JSON is invalid.",
                exception);
        }

        if (descriptor.Schema != ManifestInvariant.Schema)
        {
            throw new ProjectServiceContractException(
                "manifest_schema_unsupported",
                $"Unsupported Manifest schema: {descriptor.Schema}");
        }

        ValidateDescriptor(descriptor);

        var scope = ManifestInvariant.NormalizeScope(descriptor.Scope);
        var root = descriptorInfo.DirectoryName ?? throw new ProjectServiceContractException(
            "manifest_descriptor_root_missing",
            "Manifest descriptor has no parent directory.");
        var recordsPath = Path.Combine(root, "records-by-path.jsonl");
        var identityPath = Path.Combine(root, "identity-by-guid.jsonl");
        ValidatePayload(
            recordsPath,
            descriptor.RecordsBytes,
            descriptor.RecordsSha256,
            "manifest_records_invalid");
        ValidatePayload(
            identityPath,
            descriptor.IdentityBytes,
            descriptor.IdentitySha256,
            "manifest_identity_invalid");

        long recordCount = 0;
        long indexedCount = 0;
        ManifestRecord? previousRecord = null;
        foreach (var record in BoundedExternalJsonlSorter.Read<ManifestRecord>(
            recordsPath,
            options.Sort.MaximumRecordBytes))
        {
            ManifestInvariant.ValidateRecord(record, scope);
            if (previousRecord != null)
            {
                if (ManifestInvariant.PathComparer.Compare(previousRecord, record) > 0)
                {
                    throw new ProjectServiceContractException(
                        "manifest_records_unsorted",
                        "Manifest path records are not canonically sorted.");
                }

                ManifestInvariant.ValidateUniquePath(previousRecord, record);
            }

            recordCount++;
            indexedCount += record.State == ManifestRecordState.Indexed ? 1 : 0;
            previousRecord = record;
        }

        long identityCount = 0;
        ManifestIdentityRecord? previousIdentity = null;
        foreach (var identity in BoundedExternalJsonlSorter.Read<ManifestIdentityRecord>(
            identityPath,
            options.Sort.MaximumRecordBytes))
        {
            ValidateIdentity(identity);
            if (previousIdentity != null)
            {
                if (ManifestInvariant.IdentityComparer.Compare(previousIdentity, identity) > 0)
                {
                    throw new ProjectServiceContractException(
                        "manifest_identity_unsorted",
                        "Manifest identity records are not canonically sorted.");
                }

                ManifestInvariant.ValidateUniqueGuid(previousIdentity, identity);
            }

            identityCount++;
            previousIdentity = identity;
        }

        if (recordCount != descriptor.RecordCount ||
            indexedCount != descriptor.IndexedRecordCount ||
            identityCount != descriptor.IndexedRecordCount)
        {
            throw new ProjectServiceContractException(
                "manifest_record_count_mismatch",
                "Manifest record or identity count does not match its descriptor.");
        }

        return new ReconcileManifestSnapshot(
            root,
            descriptorPath,
            recordsPath,
            identityPath,
            descriptor with { Scope = scope });
    }

    public static IEnumerable<ManifestRecord> ReadRecords(
        ReconcileManifestSnapshot snapshot,
        ManifestStoreOptions options)
    {
        return BoundedExternalJsonlSorter.Read<ManifestRecord>(
            snapshot.RecordsPath,
            options.Sort.MaximumRecordBytes);
    }

    public static void DeleteSnapshot(
        ProjectServicePaths projectPaths,
        ReconcileManifestSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(snapshot);
        projectPaths.AssertOwned(snapshot.Root);
        foreach (var path in new[]
        {
            snapshot.DescriptorPath,
            snapshot.RecordsPath,
            snapshot.IdentityPath
        })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        if (Directory.Exists(snapshot.Root) &&
            !Directory.EnumerateFileSystemEntries(snapshot.Root).Any())
        {
            Directory.Delete(snapshot.Root);
        }
    }

    private static IEnumerable<ManifestIdentityRecord> EnumerateIdentities(
        string recordsPath,
        int maximumRecordBytes)
    {
        foreach (var record in BoundedExternalJsonlSorter.Read<ManifestRecord>(
            recordsPath,
            maximumRecordBytes))
        {
            if (record.State == ManifestRecordState.Indexed)
            {
                yield return new ManifestIdentityRecord(record.Guid!, record.LogicalPath);
            }
        }
    }

    private static void ValidateIdentity(ManifestIdentityRecord identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        var path = ManifestInvariant.NormalizeResourcePath(identity.LogicalPath);
        if (!string.Equals(path, identity.LogicalPath, StringComparison.Ordinal) ||
            identity.Guid.Length != 32 ||
            identity.Guid.Any(character =>
                !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            throw new ProjectServiceContractException(
                "manifest_identity_record_invalid",
                "Manifest identity index contains a noncanonical record.");
        }
    }

    private static void ValidatePayload(
        string path,
        long expectedBytes,
        string expectedSha256,
        string code)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length != expectedBytes ||
            !string.Equals(
                BoundedExternalJsonlSorter.ComputeSha256(path),
                expectedSha256,
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                code,
                $"Manifest payload failed byte or SHA-256 validation: {path}");
        }
    }

    private static void ValidateDescriptor(ReconcileManifestDescriptor descriptor)
    {
        if (descriptor.RecordCount < 0 ||
            descriptor.IndexedRecordCount < 0 ||
            descriptor.IndexedRecordCount > descriptor.RecordCount ||
            descriptor.RecordsBytes < 0 ||
            descriptor.IdentityBytes < 0 ||
            descriptor.RecordsSha256 == null ||
            descriptor.RecordsSha256.Length != 64 ||
            descriptor.IdentitySha256 == null ||
            descriptor.IdentitySha256.Length != 64 ||
            descriptor.BuildMetrics == null ||
            descriptor.BuildMetrics.MaximumChunkRecordsObserved < 0 ||
            descriptor.BuildMetrics.MaximumMergeReadersObserved < 0 ||
            descriptor.BuildMetrics.InitialRunCount < 0 ||
            descriptor.BuildMetrics.MergePasses < 0)
        {
            throw new ProjectServiceContractException(
                "manifest_descriptor_shape_invalid",
                "Manifest descriptor contains invalid counts, hashes, or build metrics.");
        }
    }

    private static void WriteDescriptor(
        string path,
        ReconcileManifestDescriptor descriptor)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            descriptor,
            ProjectServiceJson.CanonicalOptions);
        if (bytes.Length + 1 > ManifestStoreOptions.MaximumDescriptorBytes)
        {
            throw new ProjectServiceContractException(
                "manifest_descriptor_too_large",
                "Manifest descriptor exceeds its hard limit.");
        }

        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);
        stream.Write(bytes);
        stream.WriteByte((byte)'\n');
        stream.Flush(flushToDisk: true);
    }
}

internal enum ManifestReconcileMode
{
    Targeted,
    Subtree,
    Full
}

internal enum ManifestReconcileReason
{
    WatcherPaths,
    WatcherBulk,
    OfflineInterval,
    ExplicitSubtree,
    PackageReplacement,
    ScopeChange,
    ManualFull,
    SelectorCapacity
}

internal sealed record ManifestReconcileIntent(
    SealedChangeBatch WatcherBatch,
    IReadOnlyList<string> SubtreeHints,
    bool OfflineInterval,
    bool ManualFull);

internal sealed record ManifestReconcilePlan(
    ManifestReconcileMode Mode,
    IReadOnlyList<ManifestReconcileReason> Reasons,
    IReadOnlyList<string> TargetPaths,
    IReadOnlyList<string> SubtreePrefixes,
    IReadOnlyList<string> PackageReplacementRoots)
{
    public bool Selects(string logicalPath)
    {
        return Mode == ManifestReconcileMode.Full ||
            TargetPaths.Any(path => ManifestInvariant.PathsEqual(path, logicalPath)) ||
            SubtreePrefixes.Any(prefix =>
                ManifestInvariant.IsUnderOrEqual(logicalPath, prefix));
    }
}

internal static class ManifestReconcilePlanner
{
    public static ManifestReconcilePlan Create(
        ManifestScopeDescriptor baselineScope,
        ManifestScopeDescriptor currentScope,
        ManifestReconcileIntent intent,
        int maximumSelectors)
    {
        ArgumentNullException.ThrowIfNull(intent);
        ArgumentNullException.ThrowIfNull(intent.WatcherBatch);
        if (maximumSelectors <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumSelectors));
        }

        var baseline = ManifestInvariant.NormalizeScope(baselineScope);
        var current = ManifestInvariant.NormalizeScope(currentScope);
        var reasons = new HashSet<ManifestReconcileReason>();
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var prefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var packageReplacements = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var baselineRoots = baseline.Roots.ToDictionary(
            root => root.LogicalRoot,
            StringComparer.OrdinalIgnoreCase);
        var currentRoots = current.Roots.ToDictionary(
            root => root.LogicalRoot,
            StringComparer.OrdinalIgnoreCase);
        var scopeChanged = !string.Equals(
            baseline.SettingsHash,
            current.SettingsHash,
            StringComparison.Ordinal) ||
            !baselineRoots.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase)
                .SetEquals(currentRoots.Keys);
        if (!scopeChanged)
        {
            foreach (var currentRoot in current.Roots)
            {
                var previous = baselineRoots[currentRoot.LogicalRoot];
                if (previous.Kind != currentRoot.Kind)
                {
                    scopeChanged = true;
                    break;
                }

                if (!string.Equals(
                    previous.ResolutionToken,
                    currentRoot.ResolutionToken,
                    StringComparison.Ordinal))
                {
                    if (currentRoot.Kind == ManifestRootKind.Assets)
                    {
                        scopeChanged = true;
                        break;
                    }

                    prefixes.Add(currentRoot.LogicalRoot);
                    packageReplacements.Add(currentRoot.LogicalRoot);
                    reasons.Add(ManifestReconcileReason.PackageReplacement);
                }
            }
        }

        if (scopeChanged)
        {
            reasons.Add(ManifestReconcileReason.ScopeChange);
        }

        if (intent.ManualFull)
        {
            reasons.Add(ManifestReconcileReason.ManualFull);
        }

        if (intent.OfflineInterval)
        {
            reasons.Add(ManifestReconcileReason.OfflineInterval);
        }

        if (intent.WatcherBatch.Selection == ReconcileSelection.Full)
        {
            reasons.Add(ManifestReconcileReason.WatcherBulk);
        }
        else
        {
            foreach (var dirty in intent.WatcherBatch.Paths)
            {
                targets.Add(ManifestInvariant.NormalizeResourcePath(dirty.ResourcePath));
            }

            if (targets.Count != 0)
            {
                reasons.Add(ManifestReconcileReason.WatcherPaths);
            }
        }

        foreach (var subtree in intent.SubtreeHints)
        {
            prefixes.Add(ManifestInvariant.NormalizeResourcePath(subtree));
            reasons.Add(ManifestReconcileReason.ExplicitSubtree);
        }

        foreach (var selector in targets.Concat(prefixes))
        {
            if (!ManifestInvariant.ScopeContainsSelector(baseline, selector) &&
                !ManifestInvariant.ScopeContainsSelector(current, selector))
            {
                throw new ProjectServiceContractException(
                    "manifest_selector_outside_scope",
                    $"Reconcile selector is outside accepted scope: {selector}");
            }
        }

        if (scopeChanged || intent.ManualFull || intent.OfflineInterval ||
            intent.WatcherBatch.Selection == ReconcileSelection.Full)
        {
            return Full(reasons, packageReplacements);
        }

        targets.RemoveWhere(path => prefixes.Any(prefix =>
            ManifestInvariant.IsUnderOrEqual(path, prefix)));
        if (targets.Count + prefixes.Count > maximumSelectors)
        {
            reasons.Add(ManifestReconcileReason.SelectorCapacity);
            return Full(reasons, packageReplacements);
        }

        return new ManifestReconcilePlan(
            prefixes.Count == 0
                ? ManifestReconcileMode.Targeted
                : ManifestReconcileMode.Subtree,
            reasons.OrderBy(reason => reason).ToArray(),
            targets.OrderBy(path => path, StringComparer.Ordinal).ToArray(),
            prefixes.OrderBy(path => path, StringComparer.Ordinal).ToArray(),
            packageReplacements.OrderBy(path => path, StringComparer.Ordinal).ToArray());
    }

    private static ManifestReconcilePlan Full(
        IEnumerable<ManifestReconcileReason> reasons,
        IEnumerable<string> packageReplacements)
    {
        return new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            reasons.OrderBy(reason => reason).ToArray(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            packageReplacements.OrderBy(path => path, StringComparer.Ordinal).ToArray());
    }

    public static string ComputePlanHash(ManifestReconcilePlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            plan,
            ProjectServiceJson.CanonicalOptions);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}

internal enum ManifestChangeKind
{
    Added,
    Changed,
    Removed,
    Moved,
    GuidReplaced,
    MissingMeta,
    OrphanMeta,
    InvalidMeta,
    RemovedFromScope,
    PackageReplaced,
    ScopeChanged
}

internal sealed record ManifestChange(
    ManifestChangeKind Kind,
    string Path,
    ManifestRecord? Previous,
    ManifestRecord? Current,
    string? Detail);

internal sealed record ManifestChangeCounts(
    long Total,
    long Added,
    long Changed,
    long Removed,
    long Moved,
    long GuidReplaced,
    long MissingMeta,
    long OrphanMeta,
    long InvalidMeta,
    long RemovedFromScope,
    long PackageReplaced,
    long ScopeChanged);

internal sealed record ManifestReconcileResult(
    ManifestReconcilePlan Plan,
    ReconcileManifestSnapshot Candidate,
    string OperationsPath,
    long OperationsBytes,
    ManifestChangeCounts Changes,
    ExternalSortMetrics OperationSortMetrics);

internal enum ManifestObservationFailure
{
    PackageUnavailable,
    EnumerationFailed,
    ProviderFailed,
    Cancelled
}

internal sealed record ManifestObservationReceipt(
    string Schema,
    string ScopeHash,
    string PlanHash,
    bool Complete,
    ManifestObservationFailure? Failure);

internal sealed class ManifestObservationSet
{
    private const string ReceiptSchema = "resdb-manifest-observation-v1";

    private ManifestObservationSet(
        ManifestObservationReceipt receipt,
        IEnumerable<ManifestRecord> records)
    {
        Receipt = receipt;
        Records = records;
    }

    public ManifestObservationReceipt Receipt { get; }

    public IEnumerable<ManifestRecord> Records { get; }

    public static ManifestObservationSet Complete(
        ManifestReconcilePlan plan,
        ManifestScopeDescriptor scope,
        IEnumerable<ManifestRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        return new ManifestObservationSet(
            CreateReceipt(plan, scope, complete: true, failure: null),
            records);
    }

    public static ManifestObservationSet Incomplete(
        ManifestReconcilePlan plan,
        ManifestScopeDescriptor scope,
        ManifestObservationFailure failure,
        IEnumerable<ManifestRecord>? provisionalRecords = null)
    {
        return new ManifestObservationSet(
            CreateReceipt(plan, scope, complete: false, failure),
            provisionalRecords ?? Array.Empty<ManifestRecord>());
    }

    public void ValidateFor(
        ManifestReconcilePlan plan,
        ManifestScopeDescriptor scope)
    {
        if (Receipt.Schema != ReceiptSchema ||
            !string.Equals(
                Receipt.ScopeHash,
                ManifestInvariant.ComputeScopeHash(scope),
                StringComparison.Ordinal) ||
            !string.Equals(
                Receipt.PlanHash,
                ManifestReconcilePlanner.ComputePlanHash(plan),
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "manifest_observation_receipt_mismatch",
                "Manifest observation receipt does not bind the selected scope and plan.");
        }

        if (!Receipt.Complete)
        {
            if (Receipt.Failure == null)
            {
                throw new ProjectServiceContractException(
                    "manifest_observation_receipt_invalid",
                    "Incomplete Manifest observation requires a failure classification.");
            }

            throw new ProjectServiceContractException(
                "manifest_observation_incomplete",
                $"Manifest observation is incomplete: {Receipt.Failure.Value}.");
        }

        if (Receipt.Failure != null)
        {
            throw new ProjectServiceContractException(
                "manifest_observation_receipt_invalid",
                "Complete Manifest observation cannot carry a failure classification.");
        }
    }

    private static ManifestObservationReceipt CreateReceipt(
        ManifestReconcilePlan plan,
        ManifestScopeDescriptor scope,
        bool complete,
        ManifestObservationFailure? failure)
    {
        return new ManifestObservationReceipt(
            ReceiptSchema,
            ManifestInvariant.ComputeScopeHash(scope),
            ManifestReconcilePlanner.ComputePlanHash(plan),
            complete,
            failure);
    }
}

internal static class ManifestReconciler
{
    private enum IdentitySide
    {
        Previous,
        Current
    }

    private sealed record IdentityDeltaCandidate(
        string Guid,
        IdentitySide Side,
        ManifestRecord Record,
        bool SuppressUnpairedChange);

    private static readonly IComparer<IdentityDeltaCandidate> IdentityDeltaComparer =
        Comparer<IdentityDeltaCandidate>.Create((left, right) =>
        {
            var guid = string.CompareOrdinal(left.Guid, right.Guid);
            if (guid != 0)
            {
                return guid;
            }

            var side = left.Side.CompareTo(right.Side);
            return side != 0
                ? side
                : ManifestInvariant.CompareLogicalPath(
                    left.Record.LogicalPath,
                    right.Record.LogicalPath);
        });

    private static readonly IComparer<IdentityDeltaCandidate> UnpairedPathComparer =
        Comparer<IdentityDeltaCandidate>.Create((left, right) =>
        {
            var path = ManifestInvariant.CompareLogicalPath(
                left.Record.LogicalPath,
                right.Record.LogicalPath);
            if (path != 0)
            {
                return path;
            }

            var side = left.Side.CompareTo(right.Side);
            return side != 0 ? side : string.CompareOrdinal(left.Guid, right.Guid);
        });

    private static readonly IComparer<ManifestChange> ChangeComparer =
        Comparer<ManifestChange>.Create((left, right) =>
        {
            var path = ManifestInvariant.CompareLogicalPath(left.Path, right.Path);
            if (path != 0)
            {
                return path;
            }

            var kind = left.Kind.CompareTo(right.Kind);
            if (kind != 0)
            {
                return kind;
            }

            var previous = string.CompareOrdinal(
                left.Previous?.LogicalPath,
                right.Previous?.LogicalPath);
            return previous != 0
                ? previous
                : string.CompareOrdinal(left.Current?.Guid, right.Current?.Guid);
        });

    public static ManifestReconcileResult Execute(
        ProjectServicePaths projectPaths,
        ReconcileManifestSnapshot baseline,
        ManifestScopeDescriptor currentScope,
        ManifestReconcilePlan plan,
        ManifestObservationSet observation,
        string outputRoot,
        ManifestStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(observation);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputRoot);
        projectPaths.AssertOwned(outputRoot);
        var normalizedScope = ManifestInvariant.NormalizeScope(currentScope);
        observation.ValidateFor(plan, normalizedScope);
        var candidateRoot = Path.Combine(outputRoot, "candidate");
        var candidate = ReconcileManifestStore.Publish(
            projectPaths,
            candidateRoot,
            normalizedScope,
            Overlay(
                baseline,
                plan,
                observation.Records,
                normalizedScope,
                options),
            options);
        var operationsPath = Path.Combine(outputRoot, "operations.jsonl");
        projectPaths.AssertOwned(operationsPath);
        var operationSortMetrics = BoundedExternalJsonlSorter.Sort(
            EnumerateChanges(baseline, candidate, plan, outputRoot, options),
            operationsPath,
            Path.Combine(outputRoot, "operation-sort"),
            options.Sort,
            ChangeComparer,
            ValidateChange,
            ValidateUniqueChange);
        var counts = CountChanges(operationsPath, options.Sort.MaximumRecordBytes);
        return new ManifestReconcileResult(
            plan,
            candidate,
            operationsPath,
            new FileInfo(operationsPath).Length,
            counts,
            operationSortMetrics);
    }

    public static IEnumerable<ManifestChange> ReadChanges(
        ManifestReconcileResult result,
        ManifestStoreOptions options)
    {
        return BoundedExternalJsonlSorter.Read<ManifestChange>(
            result.OperationsPath,
            options.Sort.MaximumRecordBytes);
    }

    private static IEnumerable<ManifestRecord> Overlay(
        ReconcileManifestSnapshot baseline,
        ManifestReconcilePlan plan,
        IEnumerable<ManifestRecord> observedRecords,
        ManifestScopeDescriptor currentScope,
        ManifestStoreOptions options)
    {
        if (plan.Mode != ManifestReconcileMode.Full)
        {
            foreach (var previous in ReconcileManifestStore.ReadRecords(baseline, options))
            {
                if (!plan.Selects(previous.LogicalPath))
                {
                    yield return previous;
                }
            }
        }

        foreach (var observed in observedRecords)
        {
            ManifestInvariant.ValidateRecord(observed, currentScope);
            if (plan.Mode != ManifestReconcileMode.Full &&
                !plan.Selects(observed.LogicalPath))
            {
                throw new ProjectServiceContractException(
                    "manifest_observation_outside_selection",
                    $"Observed record escaped the reconcile selection: {observed.LogicalPath}");
            }

            yield return observed;
        }
    }

    private static IEnumerable<ManifestChange> EnumerateChanges(
        ReconcileManifestSnapshot baseline,
        ReconcileManifestSnapshot candidate,
        ManifestReconcilePlan plan,
        string outputRoot,
        ManifestStoreOptions options)
    {
        if (plan.Reasons.Contains(ManifestReconcileReason.ScopeChange))
        {
            yield return new ManifestChange(
                ManifestChangeKind.ScopeChanged,
                "project",
                null,
                null,
                "scope_settings_or_roots_changed");
        }

        foreach (var packageRoot in plan.PackageReplacementRoots)
        {
            yield return new ManifestChange(
                ManifestChangeKind.PackageReplaced,
                packageRoot,
                null,
                null,
                "resolved_package_identity_changed");
        }

        var rawIdentityPath = Path.Combine(outputRoot, "identity-delta-raw.jsonl");
        using (var identityWriter = new BoundedJsonlWriter<IdentityDeltaCandidate>(
            rawIdentityPath,
            options.Sort.MaximumRecordBytes))
        using (var previous = ReconcileManifestStore.ReadRecords(baseline, options).GetEnumerator())
        using (var current = ReconcileManifestStore.ReadRecords(candidate, options).GetEnumerator())
        {
            var hasPrevious = previous.MoveNext();
            var hasCurrent = current.MoveNext();
            while (hasPrevious || hasCurrent)
            {
                if (!hasCurrent)
                {
                    foreach (var change in HandlePreviousOnly(
                        previous.Current,
                        candidate.Descriptor.Scope,
                        identityWriter))
                    {
                        yield return change;
                    }

                    hasPrevious = previous.MoveNext();
                    continue;
                }

                if (!hasPrevious)
                {
                    foreach (var change in HandleCurrentOnly(current.Current, identityWriter))
                    {
                        yield return change;
                    }

                    hasCurrent = current.MoveNext();
                    continue;
                }

                var comparison = StringComparer.OrdinalIgnoreCase.Compare(
                    previous.Current.LogicalPath,
                    current.Current.LogicalPath);
                if (comparison < 0)
                {
                    foreach (var change in HandlePreviousOnly(
                        previous.Current,
                        candidate.Descriptor.Scope,
                        identityWriter))
                    {
                        yield return change;
                    }

                    hasPrevious = previous.MoveNext();
                }
                else if (comparison > 0)
                {
                    foreach (var change in HandleCurrentOnly(current.Current, identityWriter))
                    {
                        yield return change;
                    }

                    hasCurrent = current.MoveNext();
                }
                else
                {
                    if (previous.Current.State == ManifestRecordState.Indexed &&
                        current.Current.State == ManifestRecordState.Indexed)
                    {
                        if (string.Equals(
                            previous.Current.Guid,
                            current.Current.Guid,
                            StringComparison.Ordinal))
                        {
                            var change = HandleSamePath(previous.Current, current.Current);
                            if (change != null)
                            {
                                yield return change;
                            }
                        }
                        else
                        {
                            identityWriter.Write(new IdentityDeltaCandidate(
                                previous.Current.Guid!,
                                IdentitySide.Previous,
                                previous.Current,
                                SuppressUnpairedChange: false));
                            identityWriter.Write(new IdentityDeltaCandidate(
                                current.Current.Guid!,
                                IdentitySide.Current,
                                current.Current,
                                SuppressUnpairedChange: false));
                        }
                    }
                    else if (previous.Current.State == ManifestRecordState.Indexed)
                    {
                        identityWriter.Write(new IdentityDeltaCandidate(
                            previous.Current.Guid!,
                            IdentitySide.Previous,
                            previous.Current,
                            SuppressUnpairedChange: true));
                        yield return Diagnostic(current.Current, previous.Current);
                    }
                    else if (current.Current.State == ManifestRecordState.Indexed)
                    {
                        identityWriter.Write(new IdentityDeltaCandidate(
                            current.Current.Guid!,
                            IdentitySide.Current,
                            current.Current,
                            SuppressUnpairedChange: false));
                    }
                    else
                    {
                        var change = HandleSamePath(previous.Current, current.Current);
                        if (change != null)
                        {
                            yield return change;
                        }
                    }

                    hasPrevious = previous.MoveNext();
                    hasCurrent = current.MoveNext();
                }
            }
        }

        var sortedIdentityPath = Path.Combine(outputRoot, "identity-delta-sorted.jsonl");
        BoundedExternalJsonlSorter.Sort(
            BoundedExternalJsonlSorter.Read<IdentityDeltaCandidate>(
                rawIdentityPath,
                options.Sort.MaximumRecordBytes),
            sortedIdentityPath,
            Path.Combine(outputRoot, "identity-delta-sort"),
            options.Sort,
            IdentityDeltaComparer,
            ValidateIdentityDelta);
        File.Delete(rawIdentityPath);
        var rawUnpairedPath = Path.Combine(outputRoot, "identity-unpaired-raw.jsonl");
        using (var unpairedWriter = new BoundedJsonlWriter<IdentityDeltaCandidate>(
            rawUnpairedPath,
            options.Sort.MaximumRecordBytes))
        {
            foreach (var change in PairIdentityChanges(
                sortedIdentityPath,
                unpairedWriter,
                options.Sort.MaximumRecordBytes))
            {
                yield return change;
            }
        }

        File.Delete(sortedIdentityPath);
        var sortedUnpairedPath = Path.Combine(outputRoot, "identity-unpaired-sorted.jsonl");
        BoundedExternalJsonlSorter.Sort(
            BoundedExternalJsonlSorter.Read<IdentityDeltaCandidate>(
                rawUnpairedPath,
                options.Sort.MaximumRecordBytes),
            sortedUnpairedPath,
            Path.Combine(outputRoot, "identity-unpaired-sort"),
            options.Sort,
            UnpairedPathComparer,
            ValidateIdentityDelta);
        File.Delete(rawUnpairedPath);
        foreach (var change in PairUnpairedByPath(
            sortedUnpairedPath,
            candidate.Descriptor.Scope,
            options.Sort.MaximumRecordBytes))
        {
            yield return change;
        }

        File.Delete(sortedUnpairedPath);
    }

    private static IEnumerable<ManifestChange> HandlePreviousOnly(
        ManifestRecord previous,
        ManifestScopeDescriptor currentScope,
        BoundedJsonlWriter<IdentityDeltaCandidate> identityWriter)
    {
        if (previous.State == ManifestRecordState.Indexed)
        {
            identityWriter.Write(new IdentityDeltaCandidate(
                previous.Guid!,
                IdentitySide.Previous,
                previous,
                SuppressUnpairedChange: false));
            yield break;
        }

        yield return Removed(previous, currentScope);
    }

    private static IEnumerable<ManifestChange> HandleCurrentOnly(
        ManifestRecord current,
        BoundedJsonlWriter<IdentityDeltaCandidate> identityWriter)
    {
        if (current.State == ManifestRecordState.Indexed)
        {
            identityWriter.Write(new IdentityDeltaCandidate(
                current.Guid!,
                IdentitySide.Current,
                current,
                SuppressUnpairedChange: false));
            yield break;
        }

        yield return Diagnostic(current, previous: null);
    }

    private static ManifestChange? HandleSamePath(
        ManifestRecord previous,
        ManifestRecord current)
    {
        if (previous == current)
        {
            return null;
        }

        if (current.State != ManifestRecordState.Indexed)
        {
            return Diagnostic(current, previous);
        }

        if (previous.State != ManifestRecordState.Indexed)
        {
            return new ManifestChange(
                ManifestChangeKind.Added,
                current.LogicalPath,
                previous,
                current,
                "identity_became_indexable");
        }

        if (!string.Equals(
            previous.LogicalPath,
            current.LogicalPath,
            StringComparison.Ordinal))
        {
            return new ManifestChange(
                ManifestChangeKind.Moved,
                current.LogicalPath,
                previous,
                current,
                "case_only_path_change");
        }

        return new ManifestChange(
            ManifestChangeKind.Changed,
            current.LogicalPath,
            previous,
            current,
            "source_or_meta_fingerprint_changed");
    }

    private static IEnumerable<ManifestChange> PairIdentityChanges(
        string path,
        BoundedJsonlWriter<IdentityDeltaCandidate> unpairedWriter,
        int maximumRecordBytes)
    {
        using var reader = new BoundedJsonlReader<IdentityDeltaCandidate>(
            path,
            maximumRecordBytes);
        string? activeGuid = null;
        IdentityDeltaCandidate? previous = null;
        IdentityDeltaCandidate? current = null;
        while (reader.TryRead(out var item))
        {
            if (activeGuid != null &&
                !string.Equals(activeGuid, item!.Guid, StringComparison.Ordinal))
            {
                var change = PairIdentity(activeGuid, previous, current, unpairedWriter);
                if (change != null)
                {
                    yield return change;
                }

                previous = null;
                current = null;
            }

            activeGuid = item!.Guid;
            if (item.Side == IdentitySide.Previous)
            {
                if (previous != null)
                {
                    throw new ProjectServiceContractException(
                        "manifest_duplicate_previous_identity",
                        $"Previous Manifest repeats active GUID: {item.Guid}");
                }

                previous = item;
            }
            else
            {
                if (current != null)
                {
                    throw new ProjectServiceContractException(
                        "manifest_duplicate_current_identity",
                        $"Current Manifest repeats active GUID: {item.Guid}");
                }

                current = item;
            }
        }

        if (activeGuid != null)
        {
            var change = PairIdentity(activeGuid, previous, current, unpairedWriter);
            if (change != null)
            {
                yield return change;
            }
        }
    }

    private static ManifestChange? PairIdentity(
        string guid,
        IdentityDeltaCandidate? previous,
        IdentityDeltaCandidate? current,
        BoundedJsonlWriter<IdentityDeltaCandidate> unpairedWriter)
    {
        if (previous != null && current != null)
        {
            return new ManifestChange(
                ManifestChangeKind.Moved,
                current.Record.LogicalPath,
                previous.Record,
                current.Record,
                "same_guid_new_path");
        }

        if (previous != null)
        {
            unpairedWriter.Write(previous);
            return null;
        }

        if (current != null)
        {
            unpairedWriter.Write(current);
            return null;
        }

        throw new ProjectServiceContractException(
            "manifest_identity_group_empty",
            $"Identity delta group has no records: {guid}");
    }

    private static IEnumerable<ManifestChange> PairUnpairedByPath(
        string path,
        ManifestScopeDescriptor currentScope,
        int maximumRecordBytes)
    {
        using var reader = new BoundedJsonlReader<IdentityDeltaCandidate>(
            path,
            maximumRecordBytes);
        string? activePath = null;
        IdentityDeltaCandidate? previous = null;
        IdentityDeltaCandidate? current = null;
        while (reader.TryRead(out var item))
        {
            if (activePath != null &&
                !ManifestInvariant.PathsEqual(activePath, item!.Record.LogicalPath))
            {
                var change = PairUnpaired(previous, current, currentScope);
                if (change != null)
                {
                    yield return change;
                }

                previous = null;
                current = null;
            }

            activePath = item!.Record.LogicalPath;
            if (item.Side == IdentitySide.Previous)
            {
                if (previous != null)
                {
                    throw new ProjectServiceContractException(
                        "manifest_duplicate_previous_path_delta",
                        $"Previous Manifest repeats path delta: {item.Record.LogicalPath}");
                }

                previous = item;
            }
            else
            {
                if (current != null)
                {
                    throw new ProjectServiceContractException(
                        "manifest_duplicate_current_path_delta",
                        $"Current Manifest repeats path delta: {item.Record.LogicalPath}");
                }

                current = item;
            }
        }

        if (activePath != null)
        {
            var change = PairUnpaired(previous, current, currentScope);
            if (change != null)
            {
                yield return change;
            }
        }
    }

    private static ManifestChange? PairUnpaired(
        IdentityDeltaCandidate? previous,
        IdentityDeltaCandidate? current,
        ManifestScopeDescriptor currentScope)
    {
        if (previous != null && current != null)
        {
            return new ManifestChange(
                ManifestChangeKind.GuidReplaced,
                current.Record.LogicalPath,
                previous.Record,
                current.Record,
                "same_path_new_guid");
        }

        if (previous != null)
        {
            return previous.SuppressUnpairedChange
                ? null
                : Removed(previous.Record, currentScope);
        }

        if (current != null)
        {
            return new ManifestChange(
                ManifestChangeKind.Added,
                current.Record.LogicalPath,
                null,
                current.Record,
                "new_guid");
        }

        throw new ProjectServiceContractException(
            "manifest_unpaired_path_group_empty",
            "Unpaired identity path group has no records.");
    }

    private static ManifestChange Removed(
        ManifestRecord previous,
        ManifestScopeDescriptor currentScope)
    {
        var inScope = ManifestInvariant.ScopeContains(currentScope, previous.LogicalPath);
        return new ManifestChange(
            inScope ? ManifestChangeKind.Removed : ManifestChangeKind.RemovedFromScope,
            previous.LogicalPath,
            previous,
            null,
            inScope ? "missing_in_final_state" : "removed_from_accepted_scope");
    }

    private static ManifestChange Diagnostic(
        ManifestRecord current,
        ManifestRecord? previous)
    {
        var (kind, detail) = current.State switch
        {
            ManifestRecordState.MissingMeta => (
                ManifestChangeKind.MissingMeta,
                "source_exists_without_meta"),
            ManifestRecordState.OrphanMeta => (
                ManifestChangeKind.OrphanMeta,
                "meta_exists_without_source"),
            ManifestRecordState.InvalidMeta => (
                ManifestChangeKind.InvalidMeta,
                current.FailureCode),
            _ => throw new ProjectServiceContractException(
                "manifest_diagnostic_state_invalid",
                "A diagnostic Manifest record has an unsupported state.")
        };
        return new ManifestChange(
            kind,
            current.LogicalPath,
            previous,
            current,
            detail);
    }

    private static void ValidateIdentityDelta(IdentityDeltaCandidate candidate)
    {
        if (candidate.Record.State != ManifestRecordState.Indexed ||
            !string.Equals(candidate.Guid, candidate.Record.Guid, StringComparison.Ordinal) ||
            (candidate.SuppressUnpairedChange && candidate.Side != IdentitySide.Previous))
        {
            throw new ProjectServiceContractException(
                "manifest_identity_delta_invalid",
                "Identity delta candidates must bind an indexed record to its GUID.");
        }
    }

    private static void ValidateChange(ManifestChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (string.IsNullOrWhiteSpace(change.Path) || change.Path.Length > 4096 ||
            (change.Previous == null && change.Current == null &&
             change.Kind is not ManifestChangeKind.PackageReplaced and
                 not ManifestChangeKind.ScopeChanged))
        {
            throw new ProjectServiceContractException(
                "manifest_change_invalid",
                "Manifest change record has an invalid shape.");
        }
    }

    private static void ValidateUniqueChange(ManifestChange previous, ManifestChange current)
    {
        if (ChangeComparer.Compare(previous, current) == 0)
        {
            throw new ProjectServiceContractException(
                "manifest_duplicate_change",
                $"Manifest diff contains duplicate change: {current.Path}");
        }
    }

    private static ManifestChangeCounts CountChanges(
        string path,
        int maximumRecordBytes)
    {
        var counts = new long[Enum.GetValues<ManifestChangeKind>().Length];
        foreach (var change in BoundedExternalJsonlSorter.Read<ManifestChange>(
            path,
            maximumRecordBytes))
        {
            ValidateChange(change);
            counts[(int)change.Kind]++;
        }

        return new ManifestChangeCounts(
            counts.Sum(),
            counts[(int)ManifestChangeKind.Added],
            counts[(int)ManifestChangeKind.Changed],
            counts[(int)ManifestChangeKind.Removed],
            counts[(int)ManifestChangeKind.Moved],
            counts[(int)ManifestChangeKind.GuidReplaced],
            counts[(int)ManifestChangeKind.MissingMeta],
            counts[(int)ManifestChangeKind.OrphanMeta],
            counts[(int)ManifestChangeKind.InvalidMeta],
            counts[(int)ManifestChangeKind.RemovedFromScope],
            counts[(int)ManifestChangeKind.PackageReplaced],
            counts[(int)ManifestChangeKind.ScopeChanged]);
    }
}
