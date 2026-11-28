using System;
using System.IO;
using UnityEngine;

namespace Xsg.ResDb
{
    /// <summary>Reads the installed manifest for display only; never controls feature availability.</summary>
    internal static class ResDbVersion
    {
        internal const string UnknownVersion = "版本未知";
        private static string displayLabel;

        internal static string DisplayLabel
        {
            get
            {
                if (displayLabel == null)
                {
                    string version;
                    try
                    {
                        version = ReadVersion(ResDbPaths.Discover().InstallRoot);
                    }
                    catch (Exception)
                    {
                        // Installation discovery must not become a gate for a display-only label.
                        version = UnknownVersion;
                    }
                    displayLabel = "ResDB · " + version;
                }
                return displayLabel;
            }
        }

        /// <summary>Reads exactly one manifest. Failure is cached by DisplayLabel until domain reload.</summary>
        internal static string ReadVersion(string installRoot)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(installRoot)) return UnknownVersion;
                string path = Path.Combine(installRoot, "package.json");
                Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
                return string.IsNullOrWhiteSpace(manifest?.version) ? UnknownVersion : manifest.version.Trim();
            }
            catch (Exception)
            {
                // Missing/unreadable metadata affects this label only; no retry, logging loop or dialog.
                return UnknownVersion;
            }
        }

        [Serializable]
        private sealed class Manifest
        {
            public string version = string.Empty;
        }
    }
}
