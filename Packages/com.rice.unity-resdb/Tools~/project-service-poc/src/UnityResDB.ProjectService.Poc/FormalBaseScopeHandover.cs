using System.Text.Json;
using E = RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static class FormalBaseScopeHandover
{
    // Only the exact reviewed retained pointer may be absent from the new config's
    // baseline. OpenActive remains strict and validates the old database as its owner.
    internal static bool IsRetained(string publication, string project, string instance, string config,
        CancellationToken token = default)
    {
        var fullPublication = Path.GetFullPath(publication);
        var suffix = Path.DirectorySeparatorChar + Path.Combine("service", "external-v1", "runtime", "worker", "index");
        if (!fullPublication.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return false;
        var root = fullPublication[..^suffix.Length];
        if (!File.Exists(Path.Combine(root, "control", "external-v1", "scope-handover.json"))) return false;
        var paths = ProjectServicePaths.Production(Path.GetDirectoryName(Path.GetDirectoryName(root))!);
        var store = new ExternalControlStore(paths);
        var current = store.ReadFormalConfiguration();
        if (current.ProjectId != project || current.InstanceId != instance || current.ConfigurationHash != config)
            throw new InvalidDataException("scope_handover_current_identity");
        var handover = E.UnityResDBScopeHandover.Load(root, current.ToCanonicalBytes());
        if (handover == null) return false;
        var activePath = Path.Combine(publication, "active-generation.json");
        E.UnityResDBAtomicFile.RequireNoReparsePointsBelow(activePath, root, "scope retained Base");
        if (new FileInfo(activePath).Length > 1024 * 1024) throw new InvalidDataException("scope_handover_pointer_size");
        if (!handover.MatchesActive(File.ReadAllBytes(activePath))) return false;
        var sourcePath = Path.Combine(store.Paths.BindingHistoryRoot, ExternalControlProtocol.ComputeSha256(handover.SourceBytes) + ".project.json");
        var source = ExternalControlProtocol.ReadCanonical<ExternalProjectConfiguration>(store.Paths, sourcePath,
            "retained scope source", value => value.Validate(paths.ProjectRoot));
        if (!source.ToCanonicalBytes().SequenceEqual(handover.SourceBytes) || source.ProjectId != project || source.InstanceId != instance ||
            source.ConfigurationHash == config) throw new InvalidDataException("scope_handover_source_identity");
        using var old = FormalResourceBaseQuerySession.OpenActive(publication, project, instance, source.ConfigurationHash, token);
        return true;
    }
    internal static string? Observe(ProjectServicePaths paths, ExternalProjectConfiguration configuration, CancellationToken token)
    {
        if (!File.Exists(Path.Combine(paths.PublicationRoot, "active-generation.json"))) return null;
        try
        {
            using var reader = FormalResourceBaseQuerySession.OpenActive(paths.PublicationRoot,
                configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash, token);
            return reader.Generation;
        }
        catch (InvalidDataException error) when (error.Message == "formal_base_schema_or_identity_invalid")
        {
            if (IsRetained(paths.PublicationRoot, configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash, token)) return null;
            throw;
        }
    }
}
