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
                var activationStore = new UnityResDBActivationStore(projectRoot);
                if (!activationStore.HasActivationFile)
                {
                    return;
                }

                settings = UnityResDBSettings.LoadWithoutAssetDatabase(projectRoot);
                if (settings.ProtocolSchemaVersion !=
                    UnityResDBProtocol.ReferenceTargetSchemaVersion)
                {
                    return;
                }

                if (!activationStore.TryValidate(
                    settings,
                    Application.unityVersion,
                    out _))
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("Unity ResDB activation check failed.\n" + exception);
                return;
            }

            try
            {
                new UnityResDBAssetChangeIngress(settings).Record(
                    importedAssets,
                    deletedAssets,
                    movedAssets,
                    movedFromAssetPaths);
            }
            catch (Exception exception)
            {
                UnityResDBEditorBootstrap.NotifyPendingChanges();
                Debug.LogError("Unity ResDB asset change ingress failed.\n" + exception);
            }
        }
    }
}
