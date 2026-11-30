using UnityEditor;

namespace RiceWithoutIce.ResDb
{
    internal sealed class ResDbAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            bool didDomainReload)
        {
            ResDbBootstrap.NotifyAssetChanges(importedAssets, deletedAssets, movedAssets, movedFromAssetPaths);
        }
    }
}
