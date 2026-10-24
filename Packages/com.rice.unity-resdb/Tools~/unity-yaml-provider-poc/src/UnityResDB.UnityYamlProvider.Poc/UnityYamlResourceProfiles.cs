namespace Rice.UnityResDB.UnityYamlProvider;

// Resource profiles are orthogonal to parse purpose and subtree semantics.
// They describe a conservative resource-family contract; they do not bypass
// YAML validation or change reference meaning.
internal enum UnityYamlResourceProfile
{
    Default,
    MaterialHybrid,
    ValueDenseCandidate,
    GraphReference
}

internal static class UnityYamlResourceProfileSelector
{
    public static UnityYamlResourceProfile Select(
        string logicalPath, long classId, string rootType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootType);

        var extension = Path.GetExtension(logicalPath).ToLowerInvariant();
        if (UnityYamlExtensionRegistry.Select(logicalPath).SourceProvider != SourceProviderKind.UnityYaml)
            return UnityYamlResourceProfile.Default;
        if (classId == 21 && string.Equals(rootType, "Material", StringComparison.Ordinal))
            return UnityYamlResourceProfile.MaterialHybrid;

        // The first value-dense candidate is deliberately narrow. Extension
        // alone is insufficient because script-defined assets are heterogeneous.
        if (classId == 74 && extension == ".anim" &&
            string.Equals(rootType, "AnimationClip", StringComparison.Ordinal))
            return UnityYamlResourceProfile.ValueDenseCandidate;

        // Only known class/root pairs are descriptive graph candidates. Unknown
        // and script-defined documents remain Default even inside graph files.
        if ((extension is ".prefab" or ".unity" or ".controller") &&
            (classId, rootType) is (1, "GameObject") or (4, "Transform") or
                (91, "AnimatorController") or (1107, "AnimatorStateMachine") or
                (29, "OcclusionCullingSettings"))
            return UnityYamlResourceProfile.GraphReference;

        return UnityYamlResourceProfile.Default;
    }

}
