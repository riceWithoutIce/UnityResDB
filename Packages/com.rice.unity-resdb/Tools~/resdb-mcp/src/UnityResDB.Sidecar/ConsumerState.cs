using System.Text;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal sealed record ConsumerActive(
    string Generation,
    string SettingsHash,
    string SnapshotManifestSha256,
    long AppliedSequence,
    string AppliedHeadManifestSha256)
{
    public static ConsumerActive FromSnapshot(ValidatedSnapshot snapshot)
    {
        var producerActive = snapshot.Active;
        return new ConsumerActive(
            snapshot.Manifest.Generation,
            snapshot.Manifest.SettingsHash,
            snapshot.ManifestSha256,
            producerActive.ProducedSequence,
            producerActive.HeadManifestSha256);
    }

    public static ConsumerActive Parse(object value)
    {
        const string context = "consumer_state.active";
        var root = UnityResDBJson.RequireObject(value, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "applied_head_manifest_sha256",
            "applied_sequence",
            "generation",
            "settings_hash",
            "snapshot_manifest_sha256");
        var result = new ConsumerActive(
            UnityResDBProtocol.RequireUuidV4(root, "generation", context),
            UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
            UnityResDBProtocol.RequireSha256(root, "snapshot_manifest_sha256", context),
            UnityResDBProtocol.RequireSafeInteger(root, "applied_sequence", context),
            UnityResDBProtocol.RequireSha256(
                root,
                "applied_head_manifest_sha256",
                context));
        result.Validate();
        return result;
    }

    public IDictionary<string, object> ToJsonObject()
    {
        Validate();
        return UnityResDBJson.Object(
            UnityResDBJson.Member("generation", Generation),
            UnityResDBJson.Member("settings_hash", SettingsHash),
            UnityResDBJson.Member("snapshot_manifest_sha256", SnapshotManifestSha256),
            UnityResDBJson.Member("applied_sequence", AppliedSequence),
            UnityResDBJson.Member(
                "applied_head_manifest_sha256",
                AppliedHeadManifestSha256));
    }

    private void Validate()
    {
        UnityResDBProtocol.RequireUuidV4(Generation, "consumer active generation");
        UnityResDBProtocol.RequireSha256(SettingsHash, "consumer active settings hash");
        UnityResDBProtocol.RequireSha256(
            SnapshotManifestSha256,
            "consumer active snapshot manifest hash");
        if (AppliedSequence < 0 || AppliedSequence > UnityResDBProtocol.MaxSafeInteger)
        {
            throw new InvalidDataException("Consumer applied_sequence is outside the safe range.");
        }

        UnityResDBProtocol.RequireSha256(
            AppliedHeadManifestSha256,
            "consumer active head manifest hash");
        if (AppliedSequence == 0 && !string.Equals(
                AppliedHeadManifestSha256,
                SnapshotManifestSha256,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "A sequence-zero consumer head must equal the snapshot manifest hash.");
        }
    }
}

internal sealed record ConsumerState(
    string ConsumerVersion,
    string ProjectId,
    string InstanceId,
    string Phase,
    ConsumerActive? Active,
    string? LastError)
{
    private static readonly HashSet<string> ValidPhases = new(
        new[] { "unavailable", "building", "applying", "ready", "failed" },
        StringComparer.Ordinal);

    public static ConsumerState Building(
        ProjectContext project,
        string consumerVersion,
        ConsumerActive? active)
    {
        return new ConsumerState(
            consumerVersion,
            project.Settings.ProjectId,
            project.Settings.InstanceId,
            "building",
            active,
            null);
    }

    public static ConsumerState Ready(
        ProjectContext project,
        string consumerVersion,
        ConsumerActive active)
    {
        return new ConsumerState(
            consumerVersion,
            project.Settings.ProjectId,
            project.Settings.InstanceId,
            "ready",
            active,
            null);
    }

    public static ConsumerState Applying(
        ProjectContext project,
        string consumerVersion,
        ConsumerActive active)
    {
        return new ConsumerState(
            consumerVersion,
            project.Settings.ProjectId,
            project.Settings.InstanceId,
            "applying",
            active ?? throw new ArgumentNullException(nameof(active)),
            null);
    }

    public static ConsumerState Failed(
        ProjectContext project,
        string consumerVersion,
        ConsumerActive? active,
        Exception error)
    {
        var message = string.IsNullOrWhiteSpace(error.Message)
            ? error.GetType().Name
            : error.Message.Normalize(NormalizationForm.FormC);
        if (message.Length > UnityResDBProtocol.MaxErrorLength)
        {
            message = message[..UnityResDBProtocol.MaxErrorLength];
        }

        return new ConsumerState(
            consumerVersion,
            project.Settings.ProjectId,
            project.Settings.InstanceId,
            "failed",
            active,
            message);
    }

    public static ConsumerState ParseCanonical(byte[] bytes)
    {
        const string context = "consumer_state";
        var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "active",
            "consumer_version",
            "instance_id",
            "last_error",
            "phase",
            "project_id",
            "protocol_schema_version",
            "state_type");
        UnityResDBProtocol.RequireConstant(root, "state_type", "consumer", context);
        UnityResDBProtocol.RequireConstant(root, "protocol_schema_version", 1, context);
        var phase = UnityResDBJson.RequireString(root, "phase", context);
        if (!ValidPhases.Contains(phase))
        {
            throw new InvalidDataException("Unsupported consumer phase: " + phase + ".");
        }

        var activeValue = UnityResDBJson.RequireMember(root, "active", context);
        var errorValue = UnityResDBJson.RequireMember(root, "last_error", context);
        string? lastError = null;
        if (errorValue != null)
        {
            if (errorValue is not string text)
            {
                throw new InvalidDataException("consumer_state.last_error must be a string or null.");
            }

            lastError = text.Normalize(NormalizationForm.FormC);
        }

        var result = new ConsumerState(
            UnityResDBProtocol.RequireVersion(
                UnityResDBJson.RequireString(root, "consumer_version", context),
                context + ".consumer_version"),
            UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
            UnityResDBProtocol.RequireSha256(root, "instance_id", context),
            phase,
            activeValue == null ? null : ConsumerActive.Parse(activeValue),
            lastError);
        result.Validate();
        return result;
    }

    public byte[] ToCanonicalBytes()
    {
        Validate();
        return UnityResDBJson.Serialize(
            UnityResDBJson.Object(
                UnityResDBJson.Member("state_type", "consumer"),
                UnityResDBJson.Member("protocol_schema_version", 1),
                UnityResDBJson.Member("consumer_version", ConsumerVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("phase", Phase),
                UnityResDBJson.Member("active", Active?.ToJsonObject()!),
                UnityResDBJson.Member("last_error", LastError!)),
            appendLf: true);
    }

    public void ValidateOwner(ProjectContext project, string expectedConsumerVersion)
    {
        ValidateProject(project);
        if (!MatchesConsumerVersion(expectedConsumerVersion))
        {
            throw new InvalidDataException(
                "Consumer state version does not match this sidecar build.");
        }
    }

    public void ValidateProject(ProjectContext project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (!string.Equals(ProjectId, project.Settings.ProjectId, StringComparison.Ordinal) ||
            !string.Equals(InstanceId, project.Settings.InstanceId, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Consumer state belongs to a different project or checkout.");
        }
    }

    public bool MatchesConsumerVersion(string expectedConsumerVersion)
    {
        return string.Equals(
            ConsumerVersion,
            UnityResDBProtocol.RequireVersion(
                expectedConsumerVersion,
                nameof(expectedConsumerVersion)),
            StringComparison.Ordinal);
    }

    private void Validate()
    {
        UnityResDBProtocol.RequireVersion(ConsumerVersion, "consumer version");
        UnityResDBProtocol.RequireUuidV4(ProjectId, "consumer project id");
        UnityResDBProtocol.RequireSha256(InstanceId, "consumer instance id");
        if (!ValidPhases.Contains(Phase))
        {
            throw new InvalidDataException("Unsupported consumer phase: " + Phase + ".");
        }

        if ((string.Equals(Phase, "ready", StringComparison.Ordinal) ||
                string.Equals(Phase, "applying", StringComparison.Ordinal)) &&
            Active == null)
        {
            throw new InvalidDataException(
                "A ready or applying consumer state requires an active generation.");
        }

        if (LastError != null &&
            (LastError.Length == 0 || LastError.Length > UnityResDBProtocol.MaxErrorLength))
        {
            throw new InvalidDataException(
                "consumer_state.last_error must contain between 1 and 4096 characters.");
        }
    }
}

internal sealed class ConsumerStateStore
{
    private readonly ProjectContext project;

    public ConsumerStateStore(ProjectContext project)
    {
        this.project = project;
        StatePath = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(project.ResDbRoot, "index", "consumer-state.json"),
            "consumer state");
    }

    public string StatePath { get; }

    public ConsumerState? Read()
    {
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            StatePath,
            project.ProjectRoot,
            "consumer state");
        if (!File.Exists(StatePath))
        {
            return null;
        }

        return ConsumerState.ParseCanonical(SidecarBoundedFile.ReadAllBytes(
            StatePath,
            SidecarResourceLimits.MaximumControlFileBytes,
            "consumer state",
            FileShare.ReadWrite | FileShare.Delete));
    }

    public void Commit(ConsumerState state)
    {
        var parent = Path.GetDirectoryName(StatePath) ?? throw new InvalidDataException(
            "Consumer state path has no parent directory.");
        Directory.CreateDirectory(parent);
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            parent,
            project.ProjectRoot,
            "consumer state directory");
        var bytes = state.ToCanonicalBytes();
        if (File.Exists(StatePath))
        {
            UnityResDBAtomicFile.Replace(project.ResDbRoot, StatePath, bytes);
        }
        else
        {
            UnityResDBAtomicFile.WriteNew(project.ResDbRoot, StatePath, bytes);
        }
    }
}
