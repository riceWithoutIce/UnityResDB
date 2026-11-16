using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FormalBaseWirePageItem(FormalBaseWireIdentity Identity, FormalBaseWireFact? Fact);

internal sealed record FormalBaseWirePage(
    string Schema,
    string Operation,
    string Mode,
    string PublicationState,
    string Generation,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    FormalBaseWireCoverage Coverage,
    string View,
    string? Query,
    string? ResourceType,
    string? Guid,
    int Limit,
    FormalBaseWirePageItem[] Items,
    int ReturnedCount,
    bool HasMore,
    string? NextCursor,
    bool? TargetInBase,
    string WatermarkState) : IFormalBaseQueryPayload;

internal sealed record FormalBasePageCursor(
    int Version,
    string Operation,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    string Generation,
    string? Query,
    string? ResourceType,
    string? Guid,
    int Limit,
    string SortVersion,
    string? LastPath,
    string? LastGuid,
    int? LastOrdinal)
{
    internal const int CurrentVersion = 1;
    internal const string Sort = "binary-v1";
    internal const int MaximumLength = 4096;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 8
    };

    internal string Encode()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(this, Json);
        var value = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        if (value.Length > MaximumLength) throw new FormalBaseQueryException("query_result_too_large");
        return value;
    }

    internal static FormalBasePageCursor Decode(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumLength ||
            value.Any(c => !(c is >= 'A' and <= 'Z') && !(c is >= 'a' and <= 'z') &&
                           !(c is >= '0' and <= '9') && c is not '-' and not '_'))
            throw new FormalBaseQueryException("invalid_cursor");
        try
        {
            var padded = value.Replace('-', '+').Replace('_', '/');
            padded += new string('=', (4 - padded.Length % 4) % 4);
            var bytes = Convert.FromBase64String(padded);
            _ = new UTF8Encoding(false, true).GetString(bytes);
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
            var root = document.RootElement;
            var names = new[] { "version", "operation", "project_id", "instance_id", "config_hash", "generation", "query",
                "resource_type", "guid", "limit", "sort_version", "last_path", "last_guid", "last_ordinal" };
            if (root.ValueKind != JsonValueKind.Object || !root.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)
                    .SequenceEqual(names.Order(StringComparer.Ordinal))) throw new InvalidDataException();
            foreach (var property in root.EnumerateObject())
                if (property.Value.ValueKind == JsonValueKind.String)
                    RequireUnicode(property.Value.GetString()!);
            var cursor = JsonSerializer.Deserialize<FormalBasePageCursor>(bytes, Json)
                ?? throw new InvalidDataException();
            if (cursor.Version != CurrentVersion || cursor.SortVersion != Sort ||
                cursor.Limit is < 1 or > 200 || cursor.Operation is not ("search_base" or "base_dependencies" or "base_references") ||
                !System.Guid.TryParseExact(cursor.ProjectId, "D", out var project) || project.Version != 4 ||
                project.ToString("D") != cursor.ProjectId || !FormalBaseCoverage.IsSha(cursor.InstanceId ?? "") ||
                !FormalBaseCoverage.IsSha(cursor.ConfigHash ?? "") || cursor.Generation == null || cursor.Encode() != value)
                throw new InvalidDataException();
            ImmutableGenerationPublisher.RequireBaseGeneration(cursor.Generation!);
            return cursor;
        }
        catch (FormalBaseQueryException) { throw new FormalBaseQueryException("invalid_cursor"); }
        catch (Exception e) when (e is JsonException or InvalidDataException or FormatException or ArgumentException or InvalidOperationException or NullReferenceException)
        { throw new FormalBaseQueryException("invalid_cursor"); }
    }

    internal static void RequireUnicode(string value)
    {
        for (var i = 0; i < value.Length; i++)
            if (char.IsSurrogate(value[i]) && (!char.IsHighSurrogate(value[i]) || i + 1 >= value.Length || !char.IsLowSurrogate(value[++i])))
                throw new FormalBaseQueryException("invalid_arguments");
    }
}
