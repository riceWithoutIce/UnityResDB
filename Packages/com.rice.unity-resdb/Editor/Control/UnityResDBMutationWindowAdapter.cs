#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
#if !RESDB_PROVIDER_VALIDATION_HARNESS
using UnityEditor;
using UnityEngine;
#endif

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Shared dispatcher with a narrow Unity boundary, so isolated controls exercise
    // the exact reservation/edit/save/failure path without launching an Editor.
    internal static class UnityResDBMutationWindowAdapter
    {
        internal interface IMaterialHost
        {
            string ProjectRoot { get; }
            string UnityVersion { get; }
            void RequireSettings(UnityResDBExternalProjectConfiguration configuration);
            string GuidAt(string logicalPath);
            bool IsDirty(string logicalPath);
            float ReadFloat(string logicalPath, string property);
            void SaveFloat(string logicalPath, string property, float value);
        }

#if !RESDB_PROVIDER_VALIDATION_HARNESS
        internal static string MutateMaterialFloat(string projectRoot, string logicalPath, string expectedGuid,
            string token, string expectedArmSha256, string propertyName, float expectedValue,
            float replacementValue, string expectedSourceSha256)
            => MutateMaterialFloat(new UnityMaterialHost(), projectRoot, logicalPath, expectedGuid, token,
                expectedArmSha256, propertyName, expectedValue, replacementValue, expectedSourceSha256);

        private sealed class UnityMaterialHost : IMaterialHost
        {
            public string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            public string UnityVersion => Application.unityVersion;
            public void RequireSettings(UnityResDBExternalProjectConfiguration configuration)
            {
                var settings = UnityResDBSettings.Load(ProjectRoot);
                settings.RequireBoundedProducerProtocol();
                if (!configuration.MatchesSettings(settings.ProjectId, settings.InstanceId,
                    settings.SettingsHash, settings.Roots, settings.Excludes))
                    throw new InvalidDataException("mutation_adapter_settings_mismatch");
            }
            public string GuidAt(string path) => AssetDatabase.AssetPathToGUID(path);
            private static Material MaterialAt(string path, string property)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || !material.HasProperty(property))
                    throw new InvalidDataException("mutation_adapter_property_missing");
                return material;
            }
            public bool IsDirty(string path) => EditorUtility.IsDirty(AssetDatabase.LoadAssetAtPath<Material>(path));
            public float ReadFloat(string path, string property) => MaterialAt(path, property).GetFloat(property);
            public void SaveFloat(string path, string property, float value)
            {
                var material = MaterialAt(path, property);
                material.SetFloat(property, value);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
                if (EditorUtility.IsDirty(material)) throw new InvalidDataException("mutation_adapter_save_not_completed");
            }
        }
#endif

        internal static string MutateMaterialFloat(IMaterialHost host, string projectRoot, string logicalPath,
            string expectedGuid, string token, string expectedArmSha256, string propertyName,
            float expectedValue, float replacementValue, string expectedSourceSha256)
        {
            if (host == null || string.IsNullOrWhiteSpace(projectRoot) || string.IsNullOrWhiteSpace(propertyName))
                throw new InvalidDataException("mutation_adapter_input_required");
            var normalizedRoot = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!string.Equals(normalizedRoot, Path.GetFullPath(host.ProjectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("mutation_adapter_wrong_editor_project");
            UnityResDBFormalObservationJournal.Logical(logicalPath);
            UnityResDBFormalObservationJournal.Uuid(token);
            UnityResDBFormalObservationJournal.Digest(expectedArmSha256);
            UnityResDBFormalObservationJournal.Digest(expectedSourceSha256);
            if (!logicalPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || expectedGuid == null ||
                expectedGuid.Length != 32 || expectedGuid.Any(c => !"0123456789abcdef".Contains(c)))
                throw new InvalidDataException("mutation_adapter_material_or_guid_invalid");
            if (float.IsNaN(expectedValue) || float.IsInfinity(expectedValue) || float.IsNaN(replacementValue) ||
                float.IsInfinity(replacementValue) || Bits(expectedValue) == Bits(replacementValue))
                throw new InvalidDataException("mutation_adapter_finite_change_required");
            var control = new UnityResDBExternalControlStore(normalizedRoot);
            var configuration = RequireBinding(host, control);
            if (!configuration.Roots.Any(root => logicalPath == root || logicalPath.StartsWith(root + "/", StringComparison.Ordinal)) ||
                new UnityResDBCoverageExclusionMatcher(configuration.Excludes).IsExcluded(logicalPath))
                throw new InvalidDataException("mutation_adapter_target_out_of_scope");
            var journal = new UnityResDBFormalObservationJournal(control.Paths.ResDbRoot,
                configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
            var sourcePath = Path.Combine(normalizedRoot, logicalPath.Replace('/', Path.DirectorySeparatorChar));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(sourcePath, normalizedRoot, "mutation target");
            IDictionary<string, object> action = null;
            IDictionary<string, object> originalProducer = null;
            try
            {
                using (journal.Lock())
                {
                    if (RequireBinding(host, control).RecordSha256 != configuration.RecordSha256)
                        throw new InvalidDataException("mutation_adapter_binding_changed");
                    var producer = journal.ReadProducer();
                    var window = journal.ReadMutationWindow(producer);
                    var admission = journal.ReadMutationAdmission(producer);
                    UnityResDBFormalObservationJournal.RequireMutationAdmission(producer, window, admission, token, expectedArmSha256, true);
                    if (!CurrentProcessMatches(producer) || !LiveServiceMatches(admission) ||
                        UnityResDBFormalObservationJournal.S(admission, "logical_path") != logicalPath ||
                        UnityResDBFormalObservationJournal.S(admission, "resource_guid") != expectedGuid ||
                        UnityResDBFormalObservationJournal.S(admission, "resource_type") != "Material" ||
                        UnityResDBFormalObservationJournal.N(journal.ValidateHead(producer), "high_watermark") != UnityResDBFormalObservationJournal.N(window, "opened_head_sequence"))
                        throw new InvalidDataException("mutation_adapter_admission_invalid");
                    var gapPath = Path.Combine(control.Paths.ResDbRoot, "service", "external-v1",
                        "formal-observation-gap-" + UnityResDBFormalObservationJournal.S(producer, "producer_epoch") + ".json");
                    if (File.Exists(gapPath)) throw new InvalidDataException("mutation_adapter_service_gap_latched");
                    RequireSource(host, logicalPath, expectedGuid, sourcePath, expectedSourceSha256, propertyName, expectedValue);
                    action = journal.BeginMutationAction(producer, admission, token, expectedSourceSha256, propertyName, UnityResDBMutationClock.Timestamp());
                    originalProducer = producer;
                }
                // The durable token claim has already happened. A failure cannot authorize
                // a second edit, even when SaveAssetIfDirty emits no callback.
                host.SaveFloat(logicalPath, propertyName, replacementValue);
                if (Bits(host.ReadFloat(logicalPath, propertyName)) != Bits(replacementValue) ||
                    UnityResDBJson.Sha256Hex(sourcePath) == expectedSourceSha256)
                    throw new InvalidDataException("mutation_adapter_save_verification_failed");
                using (journal.Lock()) journal.FinishMutationAction(originalProducer, action, "completed", "material_saved_callback_commit_pending");
                return "completed:material_saved_callback_commit_pending:" + token;
            }
            catch (Exception error)
            {
                if (action != null)
                {
                    try
                    {
                        using (journal.Lock())
                        {
                            journal.FinishMutationAction(originalProducer, action, "failed", error.Message);
                            journal.RetireMutationAttempt(originalProducer, "failed", "adapter_failed:" + error.Message);
                        }
                    }
                    catch (Exception cleanup) { error.Data["mutation_action_cleanup_failure"] = cleanup.ToString(); }
                }
                throw;
            }
        }

        private static UnityResDBExternalProjectConfiguration RequireBinding(IMaterialHost host, UnityResDBExternalControlStore store)
        {
            if (!store.TryReadConfiguration(out var configuration, out var error) || !configuration.IsFormalBinding ||
                configuration.CaptureEnabled != true || !configuration.MatchesProject(host.ProjectRoot, host.UnityVersion))
                throw new InvalidDataException("mutation_adapter_binding_unavailable:" + error);
            host.RequireSettings(configuration);
            return configuration;
        }
        private static void RequireSource(IMaterialHost host, string logicalPath, string expectedGuid, string sourcePath,
            string expectedHash, string property, float expectedValue)
        {
            if (host.GuidAt(logicalPath) != expectedGuid) throw new InvalidDataException("mutation_adapter_guid_mismatch");
            if (host.IsDirty(logicalPath)) throw new InvalidDataException("mutation_adapter_target_dirty");
            if (!File.Exists(sourcePath) || UnityResDBJson.Sha256Hex(sourcePath) != expectedHash)
                throw new InvalidDataException("mutation_adapter_source_hash_mismatch");
            if (Bits(host.ReadFloat(logicalPath, property)) != Bits(expectedValue))
                throw new InvalidDataException("mutation_adapter_expected_value_mismatch");
        }
        private static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
        private static bool CurrentProcessMatches(IDictionary<string, object> producer)
        {
            using (var process = Process.GetCurrentProcess())
                return UnityResDBFormalObservationJournal.N(producer, "editor_process_id") == process.Id &&
                    UnityResDBFormalObservationJournal.N(producer, "editor_process_start_unix_ms") == new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
        private static bool LiveServiceMatches(IDictionary<string, object> admission)
        {
            try
            {
                using (var process = Process.GetProcessById(checked((int)UnityResDBFormalObservationJournal.N(admission, "service_process_id"))))
                    return !process.HasExited && new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds() ==
                        UnityResDBFormalObservationJournal.N(admission, "service_process_start_unix_ms");
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception || e is OverflowException) { return false; }
        }
    }
}
