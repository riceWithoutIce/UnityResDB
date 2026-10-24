#if RESDB_PROVIDER_VALIDATION_HARNESS
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class PreparationWriterHarnessControl
{
    public static readonly AsyncLocal<Action<string>?> PreparationStarted = new();
    public static readonly AsyncLocal<Action<string>?> PreparationFinished = new();
    public static readonly AsyncLocal<Action?> ConflictTextMaterialized = new();
    public static readonly AsyncLocal<Action<string, StrongFileIdentityLease?>?> MetaAcquisition = new();
    public static readonly AsyncLocal<Action<string, Stream, bool>?> MetaContentStreamAcquired = new();
    public static readonly AsyncLocal<Action<string, string>?> PresenceQuery = new();
    public static readonly AsyncLocal<Func<string, FileAttributes>?> PresenceAttributes = new();
}
#endif
