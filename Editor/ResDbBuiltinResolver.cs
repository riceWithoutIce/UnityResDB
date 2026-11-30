using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using UnityEditor;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Owns bounded, session-local Editor verification of diagnostic GUIDs.</summary>
    internal sealed class ResDbBuiltinResolver : IDisposable
    {
        internal enum ReferenceState { Pending, BuiltIn, Unresolved }

        internal sealed class Resolution
        {
            public ReferenceState State;
            public string Path;
            public string Error;
        }

        private const int MaximumGuids = 1024; // Two reference categories retain at most 250 samples each.
        private const int MaximumPerTick = 8;
        private const double MillisecondsPerTick = 2;
        private static readonly ProfilerMarker ResolveMarker = new ProfilerMarker("ResDB.VerifyBuiltinReferences");
        private static readonly Resolution Pending = new Resolution { State = ReferenceState.Pending };
        private readonly Dictionary<string, Resolution> results = new Dictionary<string, Resolution>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> queue = new Queue<string>();
        private readonly HashSet<string> queued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<string, string> resolvePath;
        private Action changed;
        private bool active;
        private bool ticking;

        internal ResDbBuiltinResolver() : this(AssetDatabase.GUIDToAssetPath) { }

        // Injection supports bounded verification without mutating the AssetDatabase.
        internal ResDbBuiltinResolver(Func<string, string> resolvePath) { this.resolvePath = resolvePath; }

        internal int PendingCount => queue.Count;

        internal void Start(Action onChanged)
        {
            if (active) return;
            active = true;
            changed = onChanged;
            EditorApplication.projectChanged += Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
            EditorApplication.quitting += Dispose;
        }

        internal Resolution Get(string guid)
        {
            if (results.TryGetValue(guid, out Resolution result)) return result;
            if (active && queued.Count + results.Count < MaximumGuids && queued.Add(guid))
            {
                queue.Enqueue(guid);
                if (!ticking)
                {
                    ticking = true;
                    EditorApplication.update += Tick;
                }
            }
            return Pending;
        }

        internal static bool IsBuiltinPath(string path)
        {
            // Exact special paths only. ProjectSettings and arbitrary Library paths are not built-in collections.
            return string.Equals(path, "Library/unity default resources", StringComparison.Ordinal) ||
                string.Equals(path, "Resources/unity_builtin_extra", StringComparison.Ordinal) ||
                string.Equals(path, "Library/unity editor resources", StringComparison.Ordinal);
        }

        internal static string ExtractGuid(string code, string message)
        {
            if (code != "BUILTIN_GUID" && code != "UNRESOLVED_REFERENCE") return null;
            int start = (message ?? string.Empty).IndexOf("GUID ", StringComparison.Ordinal);
            if (start < 0) return null;
            start += 5;
            if (message.Length < start + 32 || (message.Length > start + 32 && !char.IsWhiteSpace(message[start + 32]))) return null;
            string guid = message.Substring(start, 32);
            foreach (char character in guid) if (!Uri.IsHexDigit(character)) return null;
            return guid.ToLowerInvariant();
        }

        private void Tick()
        {
            if (!active) { StopTick(); return; }
            var clock = Stopwatch.StartNew();
            int processed = 0;
            using (ResolveMarker.Auto())
            {
                while (queue.Count > 0 && processed < MaximumPerTick && clock.Elapsed.TotalMilliseconds < MillisecondsPerTick)
                {
                    string guid = queue.Dequeue();
                    queued.Remove(guid);
                    var result = new Resolution { State = ReferenceState.Unresolved };
                    try
                    {
                        result.Path = resolvePath(guid);
                        if (IsBuiltinPath(result.Path)) result.State = ReferenceState.BuiltIn;
                    }
                    catch (Exception exception)
                    {
                        result.Error = exception.Message;
                    }
                    results[guid] = result;
                    processed++;
                }
            }
            if (queue.Count == 0) StopTick();
            if (processed > 0) changed?.Invoke();
        }

        private void StopTick()
        {
            EditorApplication.update -= Tick;
            ticking = false;
        }

        internal void Invalidate()
        {
            StopTick();
            queue.Clear();
            queued.Clear();
            results.Clear();
            changed?.Invoke();
        }

        public void Dispose()
        {
            active = false;
            StopTick();
            EditorApplication.projectChanged -= Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
            EditorApplication.quitting -= Dispose;
            changed = null;
            queue.Clear();
            queued.Clear();
            results.Clear();
        }
    }
}
