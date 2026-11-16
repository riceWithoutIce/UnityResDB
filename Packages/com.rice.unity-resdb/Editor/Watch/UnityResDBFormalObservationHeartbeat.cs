#nullable disable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    [InitializeOnLoad]
    internal static class UnityResDBFormalObservationHeartbeat
    {
        private static double next;
        private static bool warned;
        private static readonly UnityResDBFormalProducerDiagnostics Diagnostics = new UnityResDBFormalProducerDiagnostics();
        static UnityResDBFormalObservationHeartbeat()
        {
            EditorApplication.update += Tick;
            EditorApplication.quitting += UnityResDBFormalObservationCapture.CloseAll;
            AssemblyReloadEvents.beforeAssemblyReload += UnityResDBFormalObservationCapture.CloseAll;
        }
        private static void Tick()
        {
            Diagnostics.Update();
            if (UnityResDBEditorBootstrap.IsImportWorkerProcess || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1;
            var project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var store = new UnityResDBExternalControlStore(project);
            Diagnostics.BeginTick(store.Paths.ResDbRoot);
            Exception failure = null;
            try
            {
                Diagnostics.Stage("configuration_enter");
                if (!store.TryReadConfiguration(out var config, out _) || config == null)
                { Diagnostics.Outcome("configuration_unavailable"); return; }
                if (!config.IsFormalBinding) { Diagnostics.Outcome("configuration_not_formal"); return; }
                if (!config.MatchesProject(project, Application.unityVersion)) { Diagnostics.Outcome("project_mismatch"); return; }
                Diagnostics.Stage("configuration_complete");
                if (config.CaptureEnabled != true)
                { UnityResDBFormalObservationCapture.Suspend(store.Paths.ResDbRoot); Diagnostics.Outcome("capture_disabled"); return; }
                Diagnostics.Stage("binding_enter");
                var binding = UnityResDBProjectBindingSettings.Load(project);
                binding.RequireFormalProducerProtocol();
                if (binding.ProjectId != config.ProjectId || binding.InstanceId != config.InstanceId || binding.SettingsHash != config.SettingsHash)
                { Diagnostics.Outcome("binding_mismatch"); return; }
                Diagnostics.Stage("binding_complete");
                UnityResDBFormalObservationCapture.PollRecovery(store.Paths, config);
                UnityResDBFormalObservationCapture.Tick(store.Paths, config, Diagnostics); warned = false;
            }
            catch (Exception error)
            {
                failure = error; Diagnostics.Outcome("exception");
                if (!warned) Debug.LogWarning("Unity ResDB formal observation unavailable: " + error.Message);
                warned = true;
            }
            finally { Diagnostics.Complete(failure); }
        }
    }
}
