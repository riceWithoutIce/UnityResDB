#if RESDB_PROVIDER_VALIDATION_HARNESS || RESDB_COST_TRACE_READER
using System.Diagnostics.Tracing;

namespace Rice.UnityResDB.ProjectService;

[EventSource(Name = "Rice-ResDB-ProviderCost")]
internal sealed class ProviderCostMeasurementEvents : EventSource
{
    internal static readonly ProviderCostMeasurementEvents Log = new();
    [Event(1, Level = EventLevel.Informational)]
    public void MeasuredStart(string nonce, int processId, long ticks) => WriteEvent(1, nonce, processId, ticks);
    [Event(2, Level = EventLevel.Informational)]
    public void MeasuredEnd(string nonce, int processId, long ticks) => WriteEvent(2, nonce, processId, ticks);
}
#endif
