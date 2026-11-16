#nullable disable

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            bool didDomainReload)
        {
            if (UnityResDBEditorBootstrap.IsImportWorkerProcess)
            {
                return;
            }

            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var settingsPath = Path.Combine(
                projectRoot,
                "ProjectSettings",
                "UnityResDBSettings.json");
            if (!File.Exists(settingsPath))
            {
                return;
            }

            UnityResDBSettings settings = null;
            try
            {
                settings = UnityResDBSettings.LoadWithoutAssetDatabase(projectRoot);
                if (settings.ProtocolSchemaVersion !=
                    UnityResDBProtocol.ReferenceTargetSchemaVersion)
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("Unity ResDB formal capture admission failed.\n" + exception);
                return;
            }

            try
            {
                var result = new UnityResDBAssetChangeIngress(settings).Record(
                    importedAssets,
                    deletedAssets,
                    movedAssets,
                    movedFromAssetPaths,
                    path =>
                    {
                        var guid = AssetDatabase.AssetPathToGUID(path);
                        return string.IsNullOrEmpty(guid) ? null : guid.ToLowerInvariant();
                    });
                if (result.Outcome == UnityResDBCaptureOutcome.Failed)
                {
                    Debug.LogError(
                        "Unity ResDB import observation capture failed: " + result.Reason);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("Unity ResDB asset change ingress failed.\n" + exception);
            }
        }
    }
}
