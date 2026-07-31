namespace Rice.UnityResDB.UnityYamlProvider;

internal enum SourceProviderKind
{
    UnityYaml,
    IdentityOnly,
    None
}

internal enum AssetNodeKind
{
    Structured,
    CodeTarget,
    Opaque
}

internal sealed record ProviderRoute(
    string Extension,
    SourceProviderKind SourceProvider,
    AssetNodeKind NodeKind,
    bool ReadsSourceContent);

internal static class UnityYamlExtensionRegistry
{
    public const string RegistryVersion = "unity-yaml-extensions-v1";

    private static readonly HashSet<string> UnityYamlExtensions = new(
        new[] { ".prefab", ".unity", ".mat", ".asset", ".anim", ".controller" },
        StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> IdentityOnlyExtensions = new(
        new[] { ".cs", ".shader" },
        StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> ReviewedUnityYamlExtensions { get; } =
        UnityYamlExtensions.OrderBy(value => value, StringComparer.Ordinal).ToArray();

    public static ProviderRoute Select(string logicalPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        if (Path.IsPathFullyQualified(logicalPath))
        {
            throw new ArgumentException(
                "Provider routing accepts only project-relative logical paths.",
                nameof(logicalPath));
        }

        var extension = Path.GetExtension(logicalPath).ToLowerInvariant();
        if (UnityYamlExtensions.Contains(extension))
        {
            return new ProviderRoute(
                extension,
                SourceProviderKind.UnityYaml,
                AssetNodeKind.Structured,
                ReadsSourceContent: true);
        }

        if (IdentityOnlyExtensions.Contains(extension))
        {
            return new ProviderRoute(
                extension,
                SourceProviderKind.IdentityOnly,
                AssetNodeKind.CodeTarget,
                ReadsSourceContent: false);
        }

        return new ProviderRoute(
            extension,
            SourceProviderKind.None,
            AssetNodeKind.Opaque,
            ReadsSourceContent: false);
    }
}
