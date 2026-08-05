using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4SceneProfileLock
{
    public const string ProfileId = "generated-scene-profile-review-v2";
    public const int ProfileVersion = 2;
    public const string ConfigurationHash =
        "95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2";

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static DocumentRangeV4ActiveProfile Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        using var stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            FileOptions.SequentialScan);
        if (stream.Length < 1 || stream.Length > DocumentRangeV4ProfileCodec.MaximumCandidateBytes)
        {
            throw new DocumentRangeV4ProfileException(
                "The locked Scene review profile has an invalid byte length.");
        }

        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1)
        {
            throw new DocumentRangeV4ProfileException(
                "The locked Scene review profile changed while it was read.");
        }

        string json;
        try
        {
            json = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new DocumentRangeV4ProfileException(
                "The locked Scene review profile is not strict UTF-8.",
                exception);
        }

        var store = new DocumentRangeV4ProfileStore();
        var receipt = store.TryPromote(json);
        if (receipt is not { Accepted: true, Changed: true } || store.Active == null)
        {
            throw new DocumentRangeV4ProfileException(
                receipt.ErrorMessage ?? "The locked Scene review profile was not promoted.");
        }

        Validate(store.Active);
        return store.Active;
    }

    public static void Validate(DocumentRangeV4ActiveProfile activeProfile)
    {
        ArgumentNullException.ThrowIfNull(activeProfile);
        var profile = activeProfile.Profile;
        if (!string.Equals(profile.ProfileId, ProfileId, StringComparison.Ordinal) ||
            profile.ProfileVersion != ProfileVersion ||
            !string.Equals(
                activeProfile.ConfigurationHash,
                ConfigurationHash,
                StringComparison.Ordinal) ||
            activeProfile.ProfileEpoch != 1 ||
            !profile.Enabled ||
            profile.ProviderProfiles.Count != 1 ||
            profile.ProviderProfiles[0] is not
            {
                ProviderKind: DocumentRangeV4ProviderKinds.Scene,
                Enabled: true,
                ParallelActivationThresholdBytes: 256L * 1024 * 1024
            })
        {
            throw new DocumentRangeV4ProfileException(
                "The Scene review profile does not match its locked identity.");
        }
    }
}
