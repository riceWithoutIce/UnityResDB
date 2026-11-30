using System;
using System.IO;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Reads the installed manifest for display only; never controls feature availability.</summary>
    internal static class ResDbVersion
    {
        internal const string UnknownVersion = "版本未知";
        private static PackageDetails installedDetails;
        private static string displayLabel;

        internal sealed class PackageDetails
        {
            internal string Version { get; }
            internal string Author { get; }
            internal string PackageName { get; }

            internal PackageDetails(string version, string author, string packageName)
            {
                Version = string.IsNullOrWhiteSpace(version) ? UnknownVersion : version.Trim();
                Author = string.IsNullOrWhiteSpace(author) ? "Unknown" : author.Trim();
                PackageName = string.IsNullOrWhiteSpace(packageName) ? "Unknown" : packageName.Trim();
            }
        }

        internal static string DisplayLabel => displayLabel ?? (displayLabel = "ResDB · " + Details.Version);

        internal static PackageDetails Details
        {
            get
            {
                if (installedDetails == null)
                {
                    try
                    {
                        installedDetails = ReadDetails(ResDbPaths.Discover().InstallRoot);
                    }
                    catch (Exception)
                    {
                        // Installation discovery must not become a gate for a display-only label.
                        installedDetails = new PackageDetails(null, null, null);
                    }
                }
                return installedDetails;
            }
        }

        internal static string ReadVersion(string installRoot) => ReadDetails(installRoot).Version;

        /// <summary>Reads exactly one manifest. Display failures are cached until domain reload.</summary>
        internal static PackageDetails ReadDetails(string installRoot)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(installRoot)) return new PackageDetails(null, null, null);
                string path = Path.Combine(installRoot, "package.json");
                Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
                return new PackageDetails(manifest?.version, manifest?.author?.name, manifest?.name);
            }
            catch (Exception)
            {
                // Missing/unreadable metadata affects this label only; no retry, logging loop or dialog.
                return new PackageDetails(null, null, null);
            }
        }

        [Serializable]
        private sealed class Manifest
        {
            public string version = string.Empty;
            public string name = string.Empty;
            public Author author;
        }

        [Serializable]
        private sealed class Author
        {
            public string name = string.Empty;
        }
    }
}
