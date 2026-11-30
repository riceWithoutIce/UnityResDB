using System.Text.Json;

namespace RiceWithoutIce.ResDb.Scanner;

internal static class PackageRoots
{
    public static IEnumerable<(string LogicalPath, string PhysicalPath)> Read(string projectRoot, Action<string, string, string> report,
        Func<string, bool>? isExcluded = null, RegisteredPackageRoot[]? registeredPackages = null)
    {
        string packages = Path.Combine(projectRoot, "Packages");
        if (!Directory.Exists(packages))
        {
            yield break;
        }

        Dictionary<string, string> embedded = new(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateDirectories(packages).OrderBy(path => path, StringComparer.Ordinal))
        {
            if (isExcluded?.Invoke("Packages/" + Path.GetFileName(path)) == true) continue;
            string manifestPath = Path.Combine(path, "package.json");
            if (!File.Exists(manifestPath))
            {
                continue;
            }

            using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            string? name = manifest.RootElement.GetProperty("name").GetString();
            if (name != null && isExcluded?.Invoke("Packages/" + name) == true) continue;
            if (!string.IsNullOrEmpty(name) && Path.GetFileName(name) == name && !embedded.TryAdd(name, path))
            {
                report("PACKAGE_NAME_CONFLICT", "Packages/" + name, "Multiple embedded packages declare the same name.");
            }
        }
        Dictionary<string, string> registered = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> conflicts = new(StringComparer.OrdinalIgnoreCase);
        foreach (RegisteredPackageRoot location in registeredPackages ?? [])
        {
            if (location == null || string.IsNullOrEmpty(location.Name) || Path.GetFileName(location.Name) != location.Name || location.Name is "." or "..") continue;
            if (isExcluded?.Invoke("Packages/" + location.Name) == true) continue;
            if (!registered.TryAdd(location.Name, location.ResolvedPath ?? string.Empty) && conflicts.Add(location.Name))
                report("PACKAGE_NAME_CONFLICT", "Packages/" + location.Name, "Multiple registered locations declare the same package name; no location was selected.");
        }
        string lockPath = Path.Combine(packages, "packages-lock.json");
        if (File.Exists(lockPath))
        {
            using JsonDocument lockFile = JsonDocument.Parse(File.ReadAllText(lockPath));
            foreach (JsonProperty package in lockFile.RootElement.GetProperty("dependencies").EnumerateObject())
            {
                string name = package.Name;
                if (name.Length == 0 || Path.GetFileName(name) != name || name is "." or "..")
                {
                    continue;
                }

                string logicalPath = "Packages/" + name;
                if (isExcluded?.Invoke(logicalPath) == true || conflicts.Contains(name))
                {
                    embedded.Remove(name);
                    continue;
                }
                // UPM's snapshot identifies the active cache even when several stale versions remain on disk.
                if (registered.TryGetValue(name, out string? registeredPath))
                {
                    embedded.Remove(name);
                    if (MatchesManifest(registeredPath, name, out string? problem))
                        yield return (logicalPath, Path.GetFullPath(registeredPath));
                    else
                        report("PACKAGE_SOURCE_UNAVAILABLE", logicalPath, problem!);
                    continue;
                }

                if (embedded.Remove(name, out string? embeddedPath))
                {
                    yield return ("Packages/" + name, embeddedPath);
                    continue;
                }

                string source = package.Value.GetProperty("source").GetString() ?? string.Empty;
                string version = package.Value.GetProperty("version").GetString() ?? string.Empty;
                string? physicalPath = null;
                if (source is "local" or "embedded" && version.StartsWith("file:", StringComparison.Ordinal))
                {
                    physicalPath = Path.GetFullPath(Path.Combine(packages, Uri.UnescapeDataString(version[5..])));
                }
                else if (source is "registry" or "builtin" or "git")
                {
                    string cache = Path.Combine(projectRoot, "Library", "PackageCache");
                    string key = source == "git" && package.Value.TryGetProperty("hash", out JsonElement hash)
                        ? hash.GetString() ?? string.Empty
                        : version;
                    if (key.Length > 0 && Path.GetFileName(key) == key)
                    {
                        physicalPath = Path.Combine(cache, name + "@" + key);
                        if (!Directory.Exists(physicalPath) && source == "git" && key.Length >= 10)
                        {
                            physicalPath = Path.Combine(cache, name + "@" + key[..10]);
                        }
                    }
                }

                if (physicalPath != null && File.Exists(Path.Combine(physicalPath, "package.json")))
                {
                    yield return ("Packages/" + name, physicalPath);
                }
                else if (source != "builtin")
                {
                    string message = source == "local-tarball"
                        ? "The local-tarball package requires its registered resolvedPath in the scan request. No cache directory was selected."
                        : "Could not locate the locked package on disk.";
                    report("PACKAGE_SOURCE_UNAVAILABLE", "Packages/" + name, message);
                }
            }
        }

        foreach ((string name, string path) in embedded)
        {
            if (isExcluded?.Invoke("Packages/" + name) != true && !conflicts.Contains(name))
                yield return ("Packages/" + name, path);
        }
    }

    private static bool MatchesManifest(string path, string expectedName, out string? problem)
    {
        problem = null;
        try
        {
            if (!Path.IsPathFullyQualified(path))
            {
                problem = "The registered package path is not absolute.";
                return false;
            }
            string manifestPath = Path.Combine(path, "package.json");
            if (!File.Exists(manifestPath))
            {
                problem = "The registered package directory or package.json is unavailable.";
                return false;
            }
            using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            if (!manifest.RootElement.TryGetProperty("name", out JsonElement name) ||
                !string.Equals(name.GetString(), expectedName, StringComparison.Ordinal))
            {
                problem = "The registered package manifest name does not match the locked package.";
                return false;
            }
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException)
        {
            problem = "Could not read the registered package manifest: " + exception.Message;
            return false;
        }
    }
}
