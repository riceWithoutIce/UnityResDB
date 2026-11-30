using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Host registration runs during InitializeOnLoad; the single selected owner starts on delayCall.</summary>
    [InitializeOnLoad]
    public static class ResDbBootstrap
    {
        private const int MaximumPendingBatches = 128;
        private static readonly Queue<string[][]> pending = new Queue<string[][]>();
        private static bool observationGap;
        private static readonly ResDbInitialization initialization = new ResDbInitialization(
            InitializeStandalone, AttachCallbacks, DetachCallbacks, ResDbService.ReleaseOwner);
        public static string Owner => initialization.Owner;
        public static string State => initialization.State.ToString();
        public static string Error => initialization.Error;

        static ResDbBootstrap()
        {
            EditorApplication.delayCall += InitializeDeferred;
            AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
            EditorApplication.quitting += Shutdown;
        }

        public static void RegisterHost(string owner, Action initialize) => initialization.RegisterHost(owner, initialize);

        private static void InitializeStandalone()
        {
            var setup = new ResDbStandaloneSetup(ResDbPaths.Discover());
            try
            {
                ResDbService.Configure("Assets", setup.Store, setup.SqliteLibrary, setup.Paths.ScannerExecutable,
                    setup.Paths, "ResDB.Standalone");
                if (ResDbService.Error != null) throw new InvalidOperationException(ResDbService.Error);
            }
            catch { setup.Dispose(); throw; }
        }

        private static void InitializeDeferred()
        {
            if (!initialization.Initialize())
            {
                ResDbService.ReportInitializationError(initialization.Error ?? "ResDB initialization did not complete.");
                return;
            }
            if (observationGap) ResDbService.NotifyObservationGap();
            while (pending.Count > 0)
            {
                string[][] batch = pending.Dequeue();
                ResDbService.NotifyAssetChanges(batch[0], batch[1], batch[2], batch[3]);
            }
            observationGap = false;
        }

        public static void NotifyAssetChanges(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (initialization.State == ResDbInitializationState.Ready)
            {
                ResDbService.NotifyAssetChanges(imported, deleted, moved, movedFrom);
                return;
            }
            if (initialization.State != ResDbInitializationState.Pending && initialization.State != ResDbInitializationState.Initializing) return;
            if (pending.Count >= MaximumPendingBatches) { observationGap = true; return; }
            pending.Enqueue(new[] { Copy(imported), Copy(deleted), Copy(moved), Copy(movedFrom) });
        }

        private static string[] Copy(string[] paths) => paths == null ? Array.Empty<string>() : (string[])paths.Clone();

        private static void AttachCallbacks()
        {
            if (!ResDbService.IsConfigured || ResDbService.ConfigurationOwner != Owner)
                throw new InvalidOperationException("ResDB initialization owner did not configure its service.");
            if (ResDbService.Error != null) throw new InvalidOperationException(ResDbService.Error);
            Events.registeredPackages -= OnRegisteredPackages;
            Events.registeredPackages += OnRegisteredPackages;
        }

        private static void DetachCallbacks() => Events.registeredPackages -= OnRegisteredPackages;

        private static void OnRegisteredPackages(PackageRegistrationEventArgs changes)
        {
            if (initialization.State == ResDbInitializationState.Ready &&
                (changes.added.Count > 0 || changes.removed.Count > 0 || changes.changedFrom.Count > 0 || changes.changedTo.Count > 0))
                ResDbService.NotifyPackageRegistrationChanged();
        }

        private static void Shutdown()
        {
            EditorApplication.delayCall -= InitializeDeferred;
            initialization.Stop();
            pending.Clear();
        }
    }
}
