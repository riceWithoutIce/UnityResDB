using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class ResDbStatusStateValues
{
    public const string Invalid = "invalid";
    public const string Missing = "missing";
    public const string Valid = "valid";
}

internal static class ResDbQueryUnavailableReasons
{
    public const string ActiveRevisionInvalid = "active_revision_invalid";
    public const string ConsumerStateInvalid = "consumer_state_invalid";
    public const string ConsumerStateMissing = "consumer_state_missing";
    public const string ConsumerStateWithoutActive = "consumer_state_without_active";
}

internal sealed class ResDbStatusService
{
    private readonly ProjectContext project;
    private readonly ResDbQueryManager queryManager;

    public ResDbStatusService(
        ProjectContext project,
        ResDbQueryManager queryManager)
    {
        this.project = project ?? throw new ArgumentNullException(nameof(project));
        this.queryManager = queryManager ?? throw new ArgumentNullException(
            nameof(queryManager));
    }

    public ResDbStatusResponse Read()
    {
        return ReadAsync().GetAwaiter().GetResult();
    }

    public async Task<ResDbStatusResponse> ReadAsync(
        CancellationToken cancellationToken = default)
    {
        var producer = ReadProducerState();
        var observation = await queryManager.ObserveStatusAsync(cancellationToken)
            .ConfigureAwait(false);
        return new ResDbStatusResponse(
            GenerationBuilder.ConsumerVersion,
            project.Settings.ProjectId,
            project.Settings.InstanceId,
            project.Settings.SettingsHash,
            ResDbCoverageStatus.From(project.Settings.Coverage),
            producer,
            observation.Consumer,
            observation.Query);
    }

    private ResDbProducerStatus ReadProducerState()
    {
        var path = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(project.ResDbRoot, "state", "producer-state.json"),
            "MCP producer state");
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            path,
            project.ProjectRoot,
            "MCP producer state");
        if (!File.Exists(path))
        {
            return ResDbProducerStatus.Missing();
        }

        try
        {
            var state = ProducerState.ParseCanonical(SidecarBoundedFile.ReadAllBytes(
                UnityResDBAtomicFile.GetFileSystemPath(path),
                SidecarResourceLimits.MaximumControlFileBytes,
                "MCP producer state",
                FileShare.ReadWrite | FileShare.Delete));
            if (!string.Equals(
                    state.ProjectId,
                    project.Settings.ProjectId,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    state.InstanceId,
                    project.Settings.InstanceId,
                    StringComparison.Ordinal) ||
                state.ProtocolSchemaVersion != project.Settings.ProtocolSchemaVersion)
            {
                throw new InvalidDataException(
                    "Producer state belongs to a different project or checkout.");
            }

            return ResDbProducerStatus.Valid(state);
        }
        catch (Exception error) when (IsExpectedReadFailure(error))
        {
            return ResDbProducerStatus.Invalid();
        }
    }

    private static bool IsExpectedReadFailure(Exception error)
    {
        return error is ArgumentException or
            InvalidDataException or
            InvalidOperationException or
            IOException or
            SqliteException or
            UnauthorizedAccessException;
    }
}

internal sealed record ResDbStatusResponse
{
    public ResDbStatusResponse(
        string serverVersion,
        string projectId,
        string instanceId,
        string settingsHash,
        ResDbCoverageStatus coverage,
        ResDbProducerStatus producer,
        ResDbConsumerStatus consumer,
        ResDbQueryStatus query)
    {
        ServerVersion = serverVersion;
        ProjectId = projectId;
        InstanceId = instanceId;
        SettingsHash = settingsHash;
        Coverage = coverage;
        Producer = producer;
        Consumer = consumer;
        Query = query;
    }

    [JsonPropertyName("status_schema_version")]
    public int StatusSchemaVersion => 1;

    [JsonPropertyName("server_version")]
    public string ServerVersion { get; }

    [JsonPropertyName("transport")]
    public string Transport => "stdio";

    [JsonPropertyName("read_only")]
    public bool ReadOnly => true;

    [JsonPropertyName("project_id")]
    public string ProjectId { get; }

    [JsonPropertyName("instance_id")]
    public string InstanceId { get; }

    [JsonPropertyName("settings_hash")]
    public string SettingsHash { get; }

    [JsonPropertyName("coverage")]
    public ResDbCoverageStatus Coverage { get; }

    [JsonPropertyName("producer")]
    public ResDbProducerStatus Producer { get; }

    [JsonPropertyName("consumer")]
    public ResDbConsumerStatus Consumer { get; }

    [JsonPropertyName("query")]
    public ResDbQueryStatus Query { get; }
}

internal sealed record ResDbCoverageStatus
{
    private ResDbCoverageStatus(CoverageContract coverage)
    {
        SettingsSchemaVersion = coverage.SettingsSchemaVersion;
        ProtocolSchemaVersion = coverage.ProtocolSchemaVersion;
        Policy = coverage.Policy;
        Roots = coverage.Roots.ToArray();
        Excludes = coverage.Excludes.ToArray();
        IncludedMainTypes = coverage.IncludedMainTypes.ToArray();
        ExcludedMainTypes = coverage.ExcludedMainTypes.ToArray();
        IncludedTextExtensions = coverage.IncludedTextExtensions.ToArray();
        AdditionalExcludedExtensions = coverage.AdditionalExcludedExtensions.ToArray();
        ReferenceTargetMainTypes = coverage.ReferenceTargetMainTypes.ToArray();
    }

    [JsonPropertyName("settings_schema_version")]
    public int SettingsSchemaVersion { get; }

    [JsonPropertyName("protocol_schema_version")]
    public int ProtocolSchemaVersion { get; }

    [JsonPropertyName("policy")]
    public string Policy { get; }

    [JsonPropertyName("roots")]
    public IReadOnlyList<string> Roots { get; }

    [JsonPropertyName("excludes")]
    public IReadOnlyList<string> Excludes { get; }

    [JsonPropertyName("included_main_types")]
    public IReadOnlyList<string> IncludedMainTypes { get; }

    [JsonPropertyName("excluded_main_types")]
    public IReadOnlyList<string> ExcludedMainTypes { get; }

    [JsonPropertyName("included_text_extensions")]
    public IReadOnlyList<string> IncludedTextExtensions { get; }

    [JsonPropertyName("additional_excluded_extensions")]
    public IReadOnlyList<string> AdditionalExcludedExtensions { get; }

    [JsonPropertyName("reference_target_main_types")]
    public IReadOnlyList<string> ReferenceTargetMainTypes { get; }

    public static ResDbCoverageStatus From(CoverageContract coverage)
    {
        return new ResDbCoverageStatus(
            coverage ?? throw new ArgumentNullException(nameof(coverage)));
    }
}

internal sealed record ResDbProducerStatus
{
    private ResDbProducerStatus(
        string state,
        string? phase,
        bool? dirty,
        long? pendingCount,
        string? generation,
        long? sequence)
    {
        State = state;
        Phase = phase;
        Dirty = dirty;
        PendingCount = pendingCount;
        Generation = generation;
        Sequence = sequence;
    }

    [JsonPropertyName("state")]
    public string State { get; }

    [JsonPropertyName("phase")]
    public string? Phase { get; }

    [JsonPropertyName("dirty")]
    public bool? Dirty { get; }

    [JsonPropertyName("pending_count")]
    public long? PendingCount { get; }

    [JsonPropertyName("generation")]
    public string? Generation { get; }

    [JsonPropertyName("sequence")]
    public long? Sequence { get; }

    public static ResDbProducerStatus Missing()
    {
        return new ResDbProducerStatus(
            ResDbStatusStateValues.Missing,
            null,
            null,
            null,
            null,
            null);
    }

    public static ResDbProducerStatus Invalid()
    {
        return new ResDbProducerStatus(
            ResDbStatusStateValues.Invalid,
            null,
            null,
            null,
            null,
            null);
    }

    public static ResDbProducerStatus Valid(ProducerState state)
    {
        return new ResDbProducerStatus(
            ResDbStatusStateValues.Valid,
            state.Phase,
            state.Dirty,
            state.PendingCount,
            state.Active?.Generation,
            state.Active?.ProducedSequence);
    }
}

internal sealed record ResDbConsumerStatus
{
    private ResDbConsumerStatus(
        string state,
        string? phase,
        string? generation,
        long? sequence)
    {
        State = state;
        Phase = phase;
        Generation = generation;
        Sequence = sequence;
    }

    [JsonPropertyName("state")]
    public string State { get; }

    [JsonPropertyName("phase")]
    public string? Phase { get; }

    [JsonPropertyName("generation")]
    public string? Generation { get; }

    [JsonPropertyName("sequence")]
    public long? Sequence { get; }

    public static ResDbConsumerStatus Missing()
    {
        return new ResDbConsumerStatus(
            ResDbStatusStateValues.Missing,
            null,
            null,
            null);
    }

    public static ResDbConsumerStatus Invalid()
    {
        return new ResDbConsumerStatus(
            ResDbStatusStateValues.Invalid,
            null,
            null,
            null);
    }

    public static ResDbConsumerStatus Valid(ConsumerState state)
    {
        return new ResDbConsumerStatus(
            ResDbStatusStateValues.Valid,
            state.Phase,
            state.Active?.Generation,
            state.Active?.AppliedSequence);
    }
}

internal sealed record ResDbQueryStatus
{
    private ResDbQueryStatus(
        bool available,
        string? unavailableReason,
        string? generation,
        long? sequence,
        string? freshness,
        IReadOnlyList<string> freshnessReasons)
    {
        Available = available;
        UnavailableReason = unavailableReason;
        Generation = generation;
        Sequence = sequence;
        Freshness = freshness;
        FreshnessReasons = freshnessReasons.ToArray();
    }

    [JsonPropertyName("available")]
    public bool Available { get; }

    [JsonPropertyName("unavailable_reason")]
    public string? UnavailableReason { get; }

    [JsonPropertyName("generation")]
    public string? Generation { get; }

    [JsonPropertyName("sequence")]
    public long? Sequence { get; }

    [JsonPropertyName("freshness")]
    public string? Freshness { get; }

    [JsonPropertyName("freshness_reasons")]
    public IReadOnlyList<string> FreshnessReasons { get; }

    public static ResDbQueryStatus FromSession(ReadQuerySession session)
    {
        return new ResDbQueryStatus(
            true,
            null,
            session.Context.Generation,
            session.Context.Sequence,
            session.Freshness.Value,
            session.Freshness.Reasons);
    }

    public static ResDbQueryStatus Unavailable(string reason)
    {
        return new ResDbQueryStatus(
            false,
            reason,
            null,
            null,
            null,
            Array.Empty<string>());
    }
}
