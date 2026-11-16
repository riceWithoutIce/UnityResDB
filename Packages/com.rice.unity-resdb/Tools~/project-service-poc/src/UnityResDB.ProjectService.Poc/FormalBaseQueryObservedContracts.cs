using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FormalBaseWireFreshness(string Schema, string Basis, string State, string Reason,
    string ProjectId, string InstanceId, string ConfigHash, string? SelectedGeneration,
    string? ProducerSessionId, string? ProducerEpoch, string? QueueEpoch,
    long? ObservedWatermark, long? AppliedWatermark, string? AppliedGeneration, string? AppliedReceiptSha256)
{
    internal static FormalBaseWireFreshness Empty(ExternalQueryWireIdentity identity, string? generation,
        string state = "not_observed", string reason = "not_observed") => new(
        "resdb-formal-base-freshness-v1", "unity_import_callbacks", state, reason,
        identity.ProjectId, identity.InstanceId, identity.ConfigHash, generation,
        null, null, null, null, null, null, null);
}

internal sealed record FormalBaseWireObserved(string Schema, IFormalBaseQueryPayload Data,
    FormalBaseWireFreshness Freshness) : IFormalBaseQueryPayload;
