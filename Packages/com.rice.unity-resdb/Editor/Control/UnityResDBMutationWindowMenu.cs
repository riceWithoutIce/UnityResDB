#nullable disable

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Explicit, one-shot control for an AI edit. The normal observation fence remains
    // five seconds; this menu only arms one selected Material or Animation asset.
    internal static class UnityResDBMutationWindowMenu
    {
        private const string MenuPath = "Tools/Unity ResDB/Arm AI Mutation Window";

        [MenuItem(MenuPath, false, 45)]
        private static void Arm()
        {
            try { Debug.Log(System.Text.Encoding.UTF8.GetString(UnityResDBJson.Serialize(ArmSelected(), true))); }
            catch (Exception exception)
            {
                Debug.LogError("Unity ResDB AI mutation window was not armed.\n" + exception);
                throw;
            }
        }

        // Reflection-accessible producer arm outcome. This is explicitly not a
        // Service admission receipt; the caller must read that separate proof.
        internal static IDictionary<string, object> ArmSelected()
        {
                var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                var selected = Selection.activeObject;
                var path = RequireSelectedPath(selected);
                var resourceType = RequireResourceType(selected, path);
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid))
                {
                    throw new InvalidDataException("mutation_window_asset_guid_missing");
                }

                var store = new UnityResDBExternalControlStore(projectRoot);
                if (!store.TryReadConfiguration(out var configuration, out var error))
                {
                    throw new InvalidDataException("formal_project_binding_unavailable:" + error);
                }

                var settings = UnityResDBSettings.Load(projectRoot);
                settings.RequireBoundedProducerProtocol();
                if (!configuration.IsFormalBinding || configuration.CaptureEnabled != true ||
                    !configuration.MatchesProject(projectRoot, Application.unityVersion) ||
                    !configuration.MatchesSettings(
                        settings.ProjectId,
                        settings.InstanceId,
                        settings.SettingsHash,
                        settings.Roots,
                        settings.Excludes))
                {
                    throw new InvalidDataException("formal_project_binding_mismatch");
                }

                var exclusions = new UnityResDBCoverageExclusionMatcher(configuration.Excludes);
                if (!configuration.Roots.Any(root =>
                        path == root || path.StartsWith(root + "/", StringComparison.Ordinal)) ||
                    exclusions.IsExcluded(path))
                {
                    throw new InvalidDataException("mutation_window_target_out_of_scope");
                }

                var token = UnityResDBFormalObservationCapture.OpenMutationWindow(
                    store.Paths,
                    configuration,
                    guid.ToLowerInvariant(),
                    path,
                    resourceType,
                    TimeSpan.FromSeconds(UnityResDBFormalObservationJournal.MaximumMutationWindowSeconds));
                var journal = new UnityResDBFormalObservationJournal(store.Paths.ResDbRoot,
                    configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
                using (journal.Lock())
                {
                    var producer = journal.ReadProducer();
                    var window = journal.ReadMutationWindow(producer);
                    if (UnityResDBFormalObservationJournal.S(window, "token") != token)
                        throw new InvalidDataException("mutation_window_arm_replaced");
                    var result = new Dictionary<string, object>(window, StringComparer.Ordinal);
                    result["schema"] = "resdb-formal-mutation-arm-outcome-v1";
                    result["arm_sha256"] = UnityResDBFormalObservationJournal.MutationWindowArmDigest(window);
                    result["admission_state"] = "producer_armed_service_admission_required";
                    return result;
                }
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateArm()
        {
            var selected = Selection.activeObject;
            if (selected == null)
            {
                return false;
            }

            var path = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(path) || path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return selected is Material && path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) ||
                selected is AnimationClip && path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase);
        }

        private static string RequireSelectedPath(UnityEngine.Object selected)
        {
            if (selected == null)
            {
                throw new InvalidDataException("mutation_window_selection_required");
            }

            var path = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(path) || path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("mutation_window_asset_path_missing");
            }

            return path.Replace('\\', '/');
        }

        private static string RequireResourceType(UnityEngine.Object selected, string path)
        {
            if (selected is Material && path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
            {
                return "Material";
            }

            if (selected is AnimationClip &&
                path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
            {
                return "Animation";
            }

            throw new InvalidDataException("mutation_window_resource_type_unsupported");
        }
    }
}
