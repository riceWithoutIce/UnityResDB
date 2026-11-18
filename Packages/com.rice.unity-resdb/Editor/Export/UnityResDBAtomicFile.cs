#nullable disable

using System;
using System.IO;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBAtomicFile
    {
        private const int BufferSize = 4096;
        private const int TemporaryTokenLength = 16;

        public static string CreateTemporaryFileName()
        {
            return ".tmp-" + Guid.NewGuid().ToString("N").Substring(0, TemporaryTokenLength);
        }

        public static string GetDefaultResDbRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            return Path.GetFullPath(Path.Combine(projectRoot, "Library", "ResDB"))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        public static string RequireUnder(string resDbRoot, string path, string description)
        {
            var fullRoot = NormalizeRoot(resDbRoot);
            var fullPath = NormalizePath(path, nameof(path));
            if (!fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, PathComparison))
            {
                throw new InvalidDataException(
                    (description ?? "path") + " escapes the project-local Library/ResDB root.");
            }

            return fullPath;
        }

        public static string RequireUnderOrEqual(string resDbRoot, string path, string description)
        {
            var fullRoot = NormalizeRoot(resDbRoot);
            var fullPath = NormalizePath(path, nameof(path));
            if (!string.Equals(fullPath, fullRoot, PathComparison) &&
                !fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, PathComparison))
            {
                throw new InvalidDataException(
                    (description ?? "path") + " escapes the project-local Library/ResDB root.");
            }

            return fullPath;
        }

        public static void RequireNoReparsePointsBelow(
            string path,
            string boundaryRoot,
            string description)
        {
            var fullBoundary = NormalizeRoot(boundaryRoot);
            var fullPath = RequireUnderOrEqual(fullBoundary, path, description);
            var relative = fullPath.Substring(fullBoundary.Length).TrimStart(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var current = fullBoundary;
            RequireNotReparsePoint(current, description);
            foreach (var segment in relative.Split(new[]
            {
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            }, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, segment);
                RequireNotReparsePoint(current, description);
            }
        }

        public static string GetFileSystemPath(string path)
        {
            return GetFileSystemPath(path, forceExtendedPath: false);
        }

        public static void MoveDirectory(
            string resDbRoot,
            string sourcePath,
            string destinationPath)
        {
            Move(resDbRoot, sourcePath, destinationPath, directory: true);
        }

        public static void MoveFile(
            string resDbRoot,
            string sourcePath,
            string destinationPath)
        {
            Move(resDbRoot, sourcePath, destinationPath, directory: false);
        }

        private static string GetFileSystemPath(string path, bool forceExtendedPath)
        {
            var fullPath = NormalizePath(path, nameof(path));
            if (Path.DirectorySeparatorChar != '\\' ||
                fullPath.StartsWith(@"\\?\", StringComparison.Ordinal) ||
                (!forceExtendedPath && fullPath.Length < 248))
            {
                return fullPath;
            }

            return fullPath.StartsWith(@"\\", StringComparison.Ordinal)
                ? @"\\?\UNC\" + fullPath.Substring(2)
                : @"\\?\" + fullPath;
        }

        public static void WriteNew(string resDbRoot, string finalPath, byte[] bytes)
        {
            Write(resDbRoot, finalPath, bytes, replaceExisting: false);
        }

        public static void Replace(string resDbRoot, string finalPath, byte[] bytes)
        {
            Write(resDbRoot, finalPath, bytes, replaceExisting: true);
        }

        private static void Write(
            string resDbRoot,
            string finalPath,
            byte[] bytes,
            bool replaceExisting)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            var fullRoot = NormalizeRoot(resDbRoot);
            var fullFinalPath = RequireUnder(fullRoot, finalPath, "atomic file destination");
            var destinationDirectory = Path.GetDirectoryName(fullFinalPath);
            if (string.IsNullOrEmpty(destinationDirectory))
            {
                throw new InvalidDataException("Atomic file destination has no parent directory.");
            }

            var tempPath = Path.Combine(
                destinationDirectory,
                CreateTemporaryFileName());
            RequireUnder(fullRoot, tempPath, "atomic file temporary path");
            var forceExtendedPath = RequiresExtendedPath(fullFinalPath) ||
                RequiresExtendedPath(tempPath);
            var destinationDirectoryFileSystemPath = GetFileSystemPath(
                destinationDirectory,
                forceExtendedPath);
            var finalFileSystemPath = GetFileSystemPath(fullFinalPath, forceExtendedPath);
            var tempFileSystemPath = GetFileSystemPath(tempPath, forceExtendedPath);

            Directory.CreateDirectory(destinationDirectoryFileSystemPath);
            RequireNoReparsePointsBelow(destinationDirectory, fullRoot, "atomic file destination");
            RequireNoReparsePointsBelow(fullFinalPath, fullRoot, "atomic file destination");

            if (replaceExisting && !File.Exists(finalFileSystemPath))
            {
                throw new FileNotFoundException(
                    "Atomic replacement requires an existing destination file.",
                    fullFinalPath);
            }

            if (!replaceExisting && File.Exists(finalFileSystemPath))
            {
                throw new IOException("Create-new destination already exists: " + fullFinalPath);
            }

            try
            {
                using (var stream = new FileStream(
                    tempFileSystemPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    BufferSize,
                    FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                RequireNoReparsePointsBelow(
                    fullFinalPath,
                    fullRoot,
                    "atomic file destination");
                if (replaceExisting)
                {
                    File.Replace(tempFileSystemPath, finalFileSystemPath, null);
                }
                else
                {
                    File.Move(tempFileSystemPath, finalFileSystemPath);
                }
            }
            finally
            {
                if (File.Exists(tempFileSystemPath))
                {
                    File.Delete(tempFileSystemPath);
                }
            }
        }

        private static void Move(
            string resDbRoot,
            string sourcePath,
            string destinationPath,
            bool directory)
        {
            var fullRoot = NormalizeRoot(resDbRoot);
            var source = RequireUnder(fullRoot, sourcePath, "atomic move source");
            var destination = RequireUnder(
                fullRoot,
                destinationPath,
                "atomic move destination");
            RequireNoReparsePointsBelow(source, fullRoot, "atomic move source");
            RequireNoReparsePointsBelow(destination, fullRoot, "atomic move destination");
            var forceExtendedPath = RequiresExtendedPath(source) ||
                RequiresExtendedPath(destination);
            var sourceFileSystemPath = GetFileSystemPath(source, forceExtendedPath);
            var destinationFileSystemPath = GetFileSystemPath(
                destination,
                forceExtendedPath);
            if (directory)
            {
                Directory.Move(sourceFileSystemPath, destinationFileSystemPath);
            }
            else
            {
                File.Move(sourceFileSystemPath, destinationFileSystemPath);
            }
        }

        private static bool RequiresExtendedPath(string path)
        {
            return Path.DirectorySeparatorChar == '\\' &&
                !path.StartsWith(@"\\?\", StringComparison.Ordinal) &&
                path.Length >= 248;
        }

        private static string NormalizeRoot(string path)
        {
            return NormalizePath(path, nameof(path));
        }

        private static string NormalizePath(string path, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path is required.", parameterName);
            }

            if (Path.DirectorySeparatorChar == '\\')
            {
                if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                {
                    path = @"\\" + path.Substring(8);
                }
                else if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
                {
                    path = path.Substring(4);
                }
            }

            var result = Path.GetFullPath(path).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            if (result.Length == 0)
            {
                throw new InvalidDataException("Filesystem root is not a valid ResDB path.");
            }

            return result;
        }

        private static void RequireNotReparsePoint(string path, string description)
        {
            var fileSystemPath = GetFileSystemPath(path);
            try
            {
                if ((Directory.Exists(fileSystemPath) || File.Exists(fileSystemPath)) &&
                    (File.GetAttributes(fileSystemPath) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException(
                        (description ?? "path") + " crosses a symbolic link or junction: " + path);
                }
            }
            catch (FileNotFoundException)
            {
            }
            catch (DirectoryNotFoundException)
            {
            }
        }

        private static StringComparison PathComparison =>
            Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
    }
    // Opt-in one-shot submission. The record is a permanent attempted tombstone,
    // including the complete canonical request and its digest, before touching a slot.
    internal static class UnityResDBReservedSubmission
    {
        internal static string PathFor(string control, string id, string name)
        {
            Guid parsed;
            if (!Guid.TryParseExact(id, "D", out parsed) || parsed.ToString("D") != id ||
                id[14] != '4' || "89ab".IndexOf(id[19]) < 0)
                throw new ArgumentException("reserved_command_id");
            return Path.Combine(control, "submissions-v1", id, name);
        }

        internal static byte[] Record(byte[] request)
        {
            string hash;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(request)).Replace("-", "").ToLowerInvariant();
            return System.Text.Encoding.UTF8.GetBytes("resdb-reserved-submission-v1\n" + hash + "\n" +
                Convert.ToBase64String(request) + "\n");
        }

        internal static void Require(string root, string record, byte[] request)
        {
            Safe(root, record);
            // Missing/unreadable/partial history is UNKNOWN, never evidence of unsent work.
            if (!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(record)), Record(request)))
                throw new InvalidDataException("reserved_submission_unknown_or_conflict");
        }

        internal static void Safe(string root, string path)
        {
            UnityResDBAtomicFile.RequireUnder(root, path, "reserved submission");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, root, "reserved submission");
        }

        internal static bool Submit(string root, string record, string slot, byte[] request,
            Action beforeSlot = null)
        {
            Safe(root, record); Safe(root, slot);
            var lockPath = record + ".lock";
            Safe(root, lockPath);
            var directory = UnityResDBAtomicFile.GetFileSystemPath(Path.GetDirectoryName(record));
            Directory.CreateDirectory(directory);
            Safe(root, record);
            FileStream held; bool first;
            try { held = new FileStream(UnityResDBAtomicFile.GetFileSystemPath(lockPath),
                FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None); first = true; }
            catch (IOException) when (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(lockPath)))
            { held = new FileStream(UnityResDBAtomicFile.GetFileSystemPath(lockPath),
                FileMode.Open, FileAccess.ReadWrite, FileShare.None); first = false; }
            using (held)
            {
                if (!first || File.Exists(UnityResDBAtomicFile.GetFileSystemPath(record)))
                { Require(root, record, request); return false; }
                if (System.Linq.Enumerable.Any(Directory.EnumerateFileSystemEntries(directory),
                    path => !string.Equals(Path.GetFileName(path), Path.GetFileName(lockPath), StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("reserved_submission_unknown_directory");
                UnityResDBAtomicFile.WriteNew(root, record, Record(request));
                beforeSlot?.Invoke();
                UnityResDBAtomicFile.WriteNew(root, slot, request);
                return true;
            }
        }
    }
}
