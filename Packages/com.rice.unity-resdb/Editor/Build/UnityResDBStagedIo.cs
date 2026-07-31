using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor.PackageManager;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal interface IUnityResDBAssetPathEnumerator
    {
        IEnumerable<string> EnumerateFiles(string root);
    }

    internal sealed class UnityResDBAssetPathEnumerator : IUnityResDBAssetPathEnumerator
    {
        private readonly string projectRoot;
        private readonly UnityResDBSettings settings;

        public UnityResDBAssetPathEnumerator(UnityResDBSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            projectRoot = Path.GetFullPath(settings.ProjectRoot);
        }

        public IEnumerable<string> EnumerateFiles(string root)
        {
            var physicalRoot = ResolvePhysicalRoot(root);
            if (!Directory.Exists(physicalRoot))
            {
                throw new DirectoryNotFoundException(
                    "Configured UnityResDB coverage root is missing: " + root);
            }

            if ((File.GetAttributes(physicalRoot) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    "Configured UnityResDB coverage root cannot be a reparse point: " + root);
            }

            foreach (var physicalPath in EnumeratePhysicalFiles(physicalRoot, root))
            {
                if (physicalPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var relative = physicalPath.Substring(physicalRoot.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Replace('\\', '/');
                yield return string.IsNullOrEmpty(relative) ? root : root + "/" + relative;
            }
        }

        private IEnumerable<string> EnumeratePhysicalFiles(string physicalRoot, string assetRoot)
        {
            var stack = new Stack<IEnumerator<string>>();
            stack.Push(Directory.EnumerateFileSystemEntries(
                physicalRoot,
                "*",
                SearchOption.TopDirectoryOnly).GetEnumerator());
            try
            {
                while (stack.Count != 0)
                {
                    var current = stack.Peek();
                    if (!current.MoveNext())
                    {
                        current.Dispose();
                        stack.Pop();
                        continue;
                    }

                    var path = current.Current;
                    var attributes = File.GetAttributes(path);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        continue;
                    }

                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        var relativeDirectory = path.Substring(physicalRoot.Length)
                            .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                            .Replace('\\', '/');
                        var assetDirectory = string.IsNullOrEmpty(relativeDirectory)
                            ? assetRoot
                            : assetRoot + "/" + relativeDirectory;
                        if (!settings.ContainsPath(assetDirectory))
                        {
                            continue;
                        }

                        stack.Push(Directory.EnumerateFileSystemEntries(
                            path,
                            "*",
                            SearchOption.TopDirectoryOnly).GetEnumerator());
                        continue;
                    }

                    yield return path;
                }
            }
            finally
            {
                while (stack.Count != 0)
                {
                    stack.Pop().Dispose();
                }
            }
        }

        private string ResolvePhysicalRoot(string root)
        {
            if (string.Equals(root, "Assets", StringComparison.Ordinal) ||
                root.StartsWith("Assets/", StringComparison.Ordinal))
            {
                return Path.GetFullPath(Path.Combine(
                    projectRoot,
                    root.Replace('/', Path.DirectorySeparatorChar)));
            }

            if (!root.StartsWith("Packages/", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Unsupported Unity asset root: " + root);
            }

            var package = PackageInfo.FindForAssetPath(root);
            if (package == null || string.IsNullOrEmpty(package.assetPath) ||
                string.IsNullOrEmpty(package.resolvedPath))
            {
                throw new InvalidDataException("Unity package root could not be resolved: " + root);
            }

            var suffix = root.Length == package.assetPath.Length
                ? string.Empty
                : root.Substring(package.assetPath.Length).TrimStart('/');
            return string.IsNullOrEmpty(suffix)
                ? Path.GetFullPath(package.resolvedPath)
                : Path.GetFullPath(Path.Combine(
                    package.resolvedPath,
                    suffix.Replace('/', Path.DirectorySeparatorChar)));
        }
    }

    internal sealed class UnityResDBGuidIndex : IDisposable
    {
        private const int RecordSize = 34;

        private readonly FileStream stream;
        private readonly long recordCount;
        private readonly byte[] buffer = new byte[RecordSize];

        public UnityResDBGuidIndex(string path)
        {
            stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                4096,
                FileOptions.RandomAccess);
            if (stream.Length % RecordSize != 0)
            {
                throw new InvalidDataException("Staged GUID index length is invalid.");
            }

            recordCount = stream.Length / RecordSize;
        }

        public bool TryGetRole(string guid, out UnityResDBAssetNodeRole role)
        {
            var lower = 0L;
            var upper = recordCount - 1;
            while (lower <= upper)
            {
                var middle = lower + ((upper - lower) / 2);
                stream.Position = checked(middle * RecordSize);
                ReadExactly(stream, buffer, 0, buffer.Length);
                var comparison = CompareAsciiGuid(guid, buffer);
                if (comparison == 0)
                {
                    role = buffer[32] == (byte)'R'
                        ? UnityResDBAssetNodeRole.Resource
                        : buffer[32] == (byte)'T'
                            ? UnityResDBAssetNodeRole.ReferenceTarget
                            : throw new InvalidDataException("Staged GUID index role is invalid.");
                    if (buffer[33] != (byte)'\n')
                    {
                        throw new InvalidDataException("Staged GUID index record is malformed.");
                    }

                    return true;
                }

                if (comparison < 0)
                {
                    upper = middle - 1;
                }
                else
                {
                    lower = middle + 1;
                }
            }

            role = default(UnityResDBAssetNodeRole);
            return false;
        }

        public void Dispose()
        {
            stream.Dispose();
        }

        private static int CompareAsciiGuid(string guid, byte[] candidate)
        {
            for (var index = 0; index < 32; index++)
            {
                var difference = guid[index] - candidate[index];
                if (difference != 0)
                {
                    return difference;
                }
            }

            return 0;
        }

        internal static void ReadExactly(Stream stream, byte[] bytes, int offset, int count)
        {
            while (count > 0)
            {
                var read = stream.Read(bytes, offset, count);
                if (read == 0)
                {
                    throw new EndOfStreamException("Staged file ended unexpectedly.");
                }

                offset += read;
                count -= read;
            }
        }
    }

    internal static class UnityResDBStagedPayload
    {
        private const int StreamBufferSize = 65536;

        public static UnityResDBPayloadDescriptor Concatenate(
            string resDbRoot,
            IReadOnlyList<string> segments,
            string finalPath,
            string fileName,
            Func<byte[], byte[]> indexRecord = null,
            string indexPath = null)
        {
            var tempPath = CreateTempPath(resDbRoot, finalPath, "staged payload");
            var indexTempPath = indexPath == null
                ? null
                : CreateTempPath(resDbRoot, indexPath, "staged payload index");
            long byteCount = 0;
            long recordCount = 0;
            byte[] hash;
            try
            {
                using (var output = OpenWrite(tempPath))
                using (var indexOutput = indexTempPath == null ? null : OpenWrite(indexTempPath))
                using (var sha256 = SHA256.Create())
                {
                    foreach (var segment in segments)
                    {
                        using (var reader = new StreamReader(
                            new FileStream(
                                segment,
                                FileMode.Open,
                                FileAccess.Read,
                                FileShare.Read,
                                StreamBufferSize,
                                FileOptions.SequentialScan),
                            new UTF8Encoding(false, true),
                            false,
                            StreamBufferSize))
                        {
                            string line;
                            while ((line = reader.ReadLine()) != null)
                            {
                                var bytes = Encoding.UTF8.GetBytes(line + "\n");
                                output.Write(bytes, 0, bytes.Length);
                                sha256.TransformBlock(bytes, 0, bytes.Length, null, 0);
                                byteCount = checked(byteCount + bytes.LongLength);
                                recordCount = checked(recordCount + 1);
                                if (indexOutput != null)
                                {
                                    var indexed = indexRecord(bytes);
                                    indexOutput.Write(indexed, 0, indexed.Length);
                                }
                            }
                        }
                    }

                    sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                    output.Flush(flushToDisk: true);
                    indexOutput?.Flush(flushToDisk: true);
                    hash = (byte[])sha256.Hash.Clone();
                }

                UnityResDBAtomicFile.MoveFile(resDbRoot, tempPath, finalPath);
                if (indexTempPath != null)
                {
                    UnityResDBAtomicFile.MoveFile(resDbRoot, indexTempPath, indexPath);
                }

                return new UnityResDBPayloadDescriptor(
                    fileName,
                    recordCount,
                    byteCount,
                    ToLowerHex(hash));
            }
            catch
            {
                DeleteTemporary(tempPath);
                DeleteTemporary(indexTempPath);
                throw;
            }
        }

        public static UnityResDBPayloadDescriptor Describe(
            string path,
            string fileName)
        {
            var buffer = new byte[StreamBufferSize];
            long byteCount = 0;
            long recordCount = 0;
            var lastByte = -1;
            using (var input = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                StreamBufferSize,
                FileOptions.SequentialScan))
            using (var sha256 = SHA256.Create())
            {
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sha256.TransformBlock(buffer, 0, read, null, 0);
                    byteCount = checked(byteCount + read);
                    for (var index = 0; index < read; index++)
                    {
                        if (buffer[index] == (byte)'\n')
                        {
                            recordCount++;
                        }
                    }

                    lastByte = buffer[read - 1];
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                if (byteCount > 0 && lastByte != (byte)'\n')
                {
                    throw new InvalidDataException("Staged payload is not LF terminated.");
                }

                return new UnityResDBPayloadDescriptor(
                    fileName,
                    recordCount,
                    byteCount,
                    ToLowerHex(sha256.Hash));
            }
        }

        public static string FormatSegmentName(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return index.ToString("D16", CultureInfo.InvariantCulture) + ".jsonl";
        }

        public static IReadOnlyList<string> GetCommittedSegments(
            string directory,
            int count)
        {
            var result = new List<string>(count);
            for (var index = 0; index < count; index++)
            {
                var path = Path.Combine(directory, FormatSegmentName(index));
                if (!File.Exists(path))
                {
                    throw new InvalidDataException("Committed staged segment is missing: " + path);
                }

                result.Add(path);
            }

            return result;
        }

        public static void DeleteOrphanSegments(string directory, int committedCount)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            foreach (var path in Directory.EnumerateFiles(directory, "*.jsonl"))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ||
                    index >= committedCount)
                {
                    File.Delete(path);
                }
            }

            foreach (var path in Directory.EnumerateFiles(directory, ".tmp-*"))
            {
                File.Delete(path);
            }
        }

        public static string CreateTempPath(
            string resDbRoot,
            string finalPath,
            string description)
        {
            UnityResDBAtomicFile.RequireUnder(resDbRoot, finalPath, description);
            if (File.Exists(finalPath))
            {
                throw new IOException("Immutable staged file already exists: " + finalPath);
            }

            var parent = Path.GetDirectoryName(finalPath) ?? throw new InvalidDataException(
                description + " path has no parent directory.");
            Directory.CreateDirectory(parent);
            return UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(parent, UnityResDBAtomicFile.CreateTemporaryFileName()),
                description + " temporary file");
        }

        public static FileStream OpenWrite(string path)
        {
            return new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                StreamBufferSize,
                FileOptions.WriteThrough);
        }

        public static byte[] CreateGuidIndexRecord(UnityResDBAssetRecord asset)
        {
            return Encoding.ASCII.GetBytes(
                asset.Guid +
                (asset.NodeRole == UnityResDBAssetNodeRole.Resource ? "R" : "T") +
                "\n");
        }

        private static string ToLowerHex(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var value in bytes)
            {
                builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        private static void DeleteTemporary(string path)
        {
            if (path != null && File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
