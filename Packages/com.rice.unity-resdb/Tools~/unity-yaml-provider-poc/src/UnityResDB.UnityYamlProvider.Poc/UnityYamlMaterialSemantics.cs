namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlMaterialContext
{
    Other,
    DocumentRoot,
    Material,
    SavedProperties,
    LegacyTextureCollection,
    ValueProperties
}

// Shared by syntax validation and reference extraction. Names alone, nested
// lookalikes and a Material root on another Unity class do not activate skips.
internal static class UnityYamlMaterialSemantics
{
    public static UnityYamlMaterialContext Child(
        UnityYamlMaterialContext parent, string? key, bool documentRoot,
        long classId, bool mapping)
    {
        if (documentRoot) return UnityYamlMaterialContext.DocumentRoot;
        if (parent == UnityYamlMaterialContext.ValueProperties) return parent;
        if (parent == UnityYamlMaterialContext.DocumentRoot && classId == 21 &&
            key == "Material" && mapping) return UnityYamlMaterialContext.Material;
        if (parent == UnityYamlMaterialContext.Material && key == "m_SavedProperties" && mapping)
            return UnityYamlMaterialContext.SavedProperties;
        if (parent == UnityYamlMaterialContext.SavedProperties)
        {
            if (key is "m_Colors" or "m_Floats" or "m_Ints")
                return UnityYamlMaterialContext.ValueProperties;
            if (key == "m_TexEnvs" && mapping)
                return UnityYamlMaterialContext.LegacyTextureCollection;
        }
        return UnityYamlMaterialContext.Other;
    }

    public static bool AllowsRepeatedKey(UnityYamlMaterialContext context, string key) =>
        context == UnityYamlMaterialContext.ValueProperties ||
        (context == UnityYamlMaterialContext.LegacyTextureCollection && key == "data");

    public static UnityYamlSubtreeProcessing Processing(UnityYamlMaterialContext context) =>
        context == UnityYamlMaterialContext.ValueProperties
            ? UnityYamlSubtreeProcessing.ValidateOnly
            : UnityYamlSubtreeProcessing.ExtractReferences;
}
