using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class SqliteGenerationLayout
{
    public static string GetDatabasePath(ProjectContext project, ConsumerActive active)
    {
        return GetDatabasePath(
            project,
            active.Generation,
            active.AppliedSequence,
            active.AppliedHeadManifestSha256);
    }

    public static string GetDatabasePath(
        ProjectContext project,
        string generation,
        long sequence,
        string headManifestSha256)
    {
        UnityResDBProtocol.RequireUuidV4(generation, "SQLite generation");
        if (sequence < 0 || sequence > UnityResDBProtocol.MaxSafeInteger)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence));
        }

        UnityResDBProtocol.RequireSha256(headManifestSha256, "SQLite applied head");
        return UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(
                project.ResDbRoot,
                "index",
                "generations",
                generation,
                "schema-" + SqliteIndex.IndexSchemaVersion.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                sequence.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" +
                headManifestSha256,
                "resdb.sqlite"),
            "SQLite generation database");
    }

    public static string ResolveActiveDatabasePath(
        ProjectContext project,
        ConsumerActive active)
    {
        var current = GetDatabasePath(project, active);
        if (File.Exists(current))
        {
            return current;
        }

        var previous = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(
                project.ResDbRoot,
                "index",
                "generations",
                active.Generation,
                active.AppliedSequence.ToString(
                    System.Globalization.CultureInfo.InvariantCulture) + "-" +
                active.AppliedHeadManifestSha256,
                "resdb.sqlite"),
            "previous SQLite generation database");
        if (File.Exists(previous))
        {
            return previous;
        }

        if (active.AppliedSequence == 0)
        {
            var legacy = UnityResDBAtomicFile.RequireUnder(
                project.ResDbRoot,
                Path.Combine(
                    project.ResDbRoot,
                    "index",
                    "generations",
                    active.Generation,
                    "resdb.sqlite"),
                "legacy SQLite generation database");
            if (File.Exists(legacy))
            {
                return legacy;
            }
        }

        return current;
    }

    public static void RequireDirectoryShape(ProjectContext project, string databasePath)
    {
        var directory = Path.GetDirectoryName(databasePath) ?? throw new InvalidDataException(
            "SQLite generation database has no parent directory.");
        RequireSafePath(project, directory, "SQLite generation directory");
        RequireSafePath(project, databasePath, "SQLite generation database");
        if (!Directory.Exists(directory) || !File.Exists(databasePath))
        {
            throw new InvalidDataException(
                "Consumer active references a missing SQLite generation.");
        }

        var entries = Directory.EnumerateFileSystemEntries(directory).ToArray();
        if (IsLegacyGenerationRoot(directory, databasePath))
        {
            RequireLegacyGenerationShape(project, databasePath, entries);
            return;
        }

        if (entries.Length != 1 || !SamePath(entries[0], databasePath))
        {
            throw new InvalidDataException(
                "Immutable SQLite generation must contain only resdb.sqlite.");
        }
    }

    private static void RequireLegacyGenerationShape(
        ProjectContext project,
        string legacyDatabase,
        IReadOnlyList<string> entries)
    {
        var foundLegacyDatabase = false;
        foreach (var entry in entries)
        {
            if (SamePath(entry, legacyDatabase))
            {
                foundLegacyDatabase = true;
                continue;
            }

            if (!Directory.Exists(entry))
            {
                throw new InvalidDataException(
                    "Legacy SQLite generation contains unexpected completion evidence.");
            }

            var name = Path.GetFileName(entry);
            if (IsRevisionDirectoryName(name))
            {
                RequireRevisionDirectoryShape(project, entry, "SQLite revision sibling");
                continue;
            }

            if (string.Equals(
                    name,
                    "schema-" + SqliteIndex.IndexSchemaVersion.ToString(
                        System.Globalization.CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
            {
                RequireSchemaDirectoryShape(project, entry);
                continue;
            }

            throw new InvalidDataException(
                "Legacy SQLite generation contains unexpected completion evidence.");
        }

        if (!foundLegacyDatabase)
        {
            throw new InvalidDataException("Legacy SQLite generation database is missing.");
        }
    }

    private static void RequireSchemaDirectoryShape(ProjectContext project, string schemaDirectory)
    {
        RequireSafePath(project, schemaDirectory, "SQLite schema sibling");
        foreach (var revisionDirectory in Directory.EnumerateFileSystemEntries(schemaDirectory))
        {
            if (!Directory.Exists(revisionDirectory) ||
                !IsRevisionDirectoryName(Path.GetFileName(revisionDirectory)))
            {
                throw new InvalidDataException(
                    "SQLite schema sibling contains unexpected completion evidence.");
            }

            RequireRevisionDirectoryShape(
                project,
                revisionDirectory,
                "SQLite schema revision sibling");
        }
    }

    private static void RequireRevisionDirectoryShape(
        ProjectContext project,
        string revisionDirectory,
        string description)
    {
        RequireSafePath(project, revisionDirectory, description);
        var revisionDatabase = Path.Combine(revisionDirectory, "resdb.sqlite");
        RequireSafePath(project, revisionDatabase, description + " database");
        var revisionEntries = Directory.EnumerateFileSystemEntries(revisionDirectory).ToArray();
        if (revisionEntries.Length != 1 ||
            !File.Exists(revisionDatabase) ||
            !SamePath(revisionEntries[0], revisionDatabase))
        {
            throw new InvalidDataException(
                description + " must contain only resdb.sqlite.");
        }
    }

    private static bool IsLegacyGenerationRoot(string directory, string databasePath)
    {
        var parent = Path.GetDirectoryName(directory);
        return string.Equals(
                Path.GetFileName(databasePath),
                "resdb.sqlite",
                StringComparison.OrdinalIgnoreCase) &&
            parent != null &&
            string.Equals(
                Path.GetFileName(parent),
                "generations",
                StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRevisionDirectoryName(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var separator = value.IndexOf('-');
        if (separator <= 0 || separator == value.Length - 1 ||
            value.IndexOf('-', separator + 1) >= 0)
        {
            return false;
        }

        var sequenceText = value.Substring(0, separator);
        var head = value.Substring(separator + 1);
        if ((sequenceText.Length > 1 && sequenceText[0] == '0') ||
            !long.TryParse(
                sequenceText,
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out var sequence) ||
            sequence < 0 || sequence > UnityResDBProtocol.MaxSafeInteger)
        {
            return false;
        }

        try
        {
            UnityResDBProtocol.RequireSha256(head, "SQLite revision sibling head");
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static bool SamePath(string left, string right)
    {
        return string.Equals(
            Path.GetFullPath(left),
            Path.GetFullPath(right),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void RequireSafePath(
        ProjectContext project,
        string path,
        string description)
    {
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            path,
            project.ProjectRoot,
            description);
    }
}
