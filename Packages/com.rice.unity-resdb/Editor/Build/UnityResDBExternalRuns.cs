using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBPathIdentity
    {
        public UnityResDBPathIdentity(string path, string guid)
        {
            Path = path;
            Guid = guid;
        }

        public string Path { get; }

        public string Guid { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("guid", Guid),
                UnityResDBJson.Member("path", Path));
        }

        public static UnityResDBPathIdentity Parse(byte[] bytes)
        {
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, "staged_path_identity");
            UnityResDBJson.RequireExactMembers(root, "staged_path_identity", "guid", "path");
            var guid = UnityResDBJson.RequireString(root, "guid", "staged_path_identity");
            var path = UnityResDBJson.RequireString(root, "path", "staged_path_identity");
            if (!UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException("staged_path_identity.guid is invalid.");
            }

            UnityResDBProtocol.RequireAssetPath(path, "staged_path_identity.path");
            return new UnityResDBPathIdentity(path, guid);
        }
    }

    internal sealed class UnityResDBExternalRunCodec<T>
    {
        public UnityResDBExternalRunCodec(
            Func<T, byte[]> serialize,
            Func<byte[], T> parse,
            Comparison<T> compare,
            Action<T, T> validateEquivalent)
        {
            Serialize = serialize ?? throw new ArgumentNullException(nameof(serialize));
            Parse = parse ?? throw new ArgumentNullException(nameof(parse));
            Compare = compare ?? throw new ArgumentNullException(nameof(compare));
            ValidateEquivalent = validateEquivalent ?? throw new ArgumentNullException(
                nameof(validateEquivalent));
        }

        public Func<T, byte[]> Serialize { get; }

        public Func<byte[], T> Parse { get; }

        public Comparison<T> Compare { get; }

        public Action<T, T> ValidateEquivalent { get; }
    }

    internal static class UnityResDBExternalRuns
    {
        private const int StreamBufferSize = 65536;
        private const int MaximumRecordBytes = 1024 * 1024;

        public static readonly UnityResDBExternalRunCodec<UnityResDBCandidate> CandidateCodec =
            new UnityResDBExternalRunCodec<UnityResDBCandidate>(
                value => UnityResDBJson.Serialize(value.ToJsonObject(), appendLf: true),
                UnityResDBCandidate.Parse,
                (left, right) => string.CompareOrdinal(left.Guid, right.Guid),
                (left, right) =>
                {
                    if (!string.Equals(left.Path, right.Path, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "One staged GUID resolved to multiple paths: " + left.Guid + ".");
                    }
                });

        public static readonly UnityResDBExternalRunCodec<UnityResDBPathIdentity> PathCodec =
            new UnityResDBExternalRunCodec<UnityResDBPathIdentity>(
                value => UnityResDBJson.Serialize(value.ToJsonObject(), appendLf: true),
                UnityResDBPathIdentity.Parse,
                (left, right) => string.CompareOrdinal(left.Path, right.Path),
                (left, right) =>
                {
                    if (!string.Equals(left.Guid, right.Guid, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "One staged asset path resolved to multiple GUIDs: " + left.Path + ".");
                    }
                });

        public static readonly UnityResDBExternalRunCodec<string> GuidCodec =
            new UnityResDBExternalRunCodec<string>(
                value => Encoding.ASCII.GetBytes(value + "\n"),
                bytes =>
                {
                    var value = Encoding.ASCII.GetString(
                        bytes,
                        0,
                        bytes.Length > 0 && bytes[bytes.Length - 1] == (byte)'\n'
                            ? bytes.Length - 1
                            : bytes.Length);
                    if (!UnityResDBSettings.IsUnityGuid(value))
                    {
                        throw new InvalidDataException("Staged dependency GUID is invalid.");
                    }

                    return value;
                },
                string.CompareOrdinal,
                (left, right) => { });

        public static void WriteSortedRun<T>(
            string resDbRoot,
            string finalPath,
            IList<T> records,
            UnityResDBExternalRunCodec<T> codec)
        {
            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            var sorted = records.ToList();
            sorted.Sort(codec.Compare);
            var tempPath = CreateTempPath(resDbRoot, finalPath);
            try
            {
                using (var stream = OpenWrite(tempPath))
                {
                    T previous = default(T);
                    var hasPrevious = false;
                    foreach (var record in sorted)
                    {
                        if (hasPrevious && codec.Compare(previous, record) == 0)
                        {
                            codec.ValidateEquivalent(previous, record);
                            continue;
                        }

                        var bytes = codec.Serialize(record);
                        ValidateRecordBytes(bytes);
                        stream.Write(bytes, 0, bytes.Length);
                        previous = record;
                        hasPrevious = true;
                    }

                    stream.Flush(flushToDisk: true);
                }

                UnityResDBAtomicFile.MoveFile(resDbRoot, tempPath, finalPath);
            }
            catch
            {
                DeleteTemporary(tempPath);
                throw;
            }
        }

        public static void MergeBounded<T>(
            string resDbRoot,
            IReadOnlyList<string> inputPaths,
            string workDirectory,
            string finalPath,
            int fanIn,
            UnityResDBExternalRunCodec<T> codec)
        {
            if (inputPaths == null)
            {
                throw new ArgumentNullException(nameof(inputPaths));
            }

            if (fanIn < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(fanIn));
            }

            Directory.CreateDirectory(workDirectory);
            var current = inputPaths.ToList();
            if (current.Count == 0)
            {
                UnityResDBAtomicFile.WriteNew(resDbRoot, finalPath, Array.Empty<byte>());
                return;
            }

            var pass = 0;
            while (current.Count > fanIn)
            {
                var next = new List<string>();
                for (var offset = 0; offset < current.Count; offset += fanIn)
                {
                    var group = current.Skip(offset).Take(fanIn).ToArray();
                    var output = Path.Combine(
                        workDirectory,
                        "pass-" + pass.ToString("D4") + "-run-" +
                        next.Count.ToString("D8") + ".jsonl");
                    if (!File.Exists(output))
                    {
                        MergeOneGroup(resDbRoot, group, output, codec);
                    }

                    next.Add(output);
                }

                current = next;
                pass++;
            }

            MergeOneGroup(resDbRoot, current, finalPath, codec);
        }

        private static void MergeOneGroup<T>(
            string resDbRoot,
            IReadOnlyList<string> inputPaths,
            string finalPath,
            UnityResDBExternalRunCodec<T> codec)
        {
            var tempPath = CreateTempPath(resDbRoot, finalPath);
            var cursors = new List<RunCursor<T>>();
            try
            {
                foreach (var inputPath in inputPaths)
                {
                    var cursor = new RunCursor<T>(inputPath, codec);
                    if (cursor.MoveNext())
                    {
                        cursors.Add(cursor);
                    }
                    else
                    {
                        cursor.Dispose();
                    }
                }

                using (var output = OpenWrite(tempPath))
                {
                    T previous = default(T);
                    var hasPrevious = false;
                    while (cursors.Count > 0)
                    {
                        var minimumIndex = 0;
                        for (var index = 1; index < cursors.Count; index++)
                        {
                            if (codec.Compare(cursors[index].Current, cursors[minimumIndex].Current) < 0)
                            {
                                minimumIndex = index;
                            }
                        }

                        var value = cursors[minimumIndex].Current;
                        if (hasPrevious && codec.Compare(previous, value) == 0)
                        {
                            codec.ValidateEquivalent(previous, value);
                        }
                        else
                        {
                            var bytes = codec.Serialize(value);
                            ValidateRecordBytes(bytes);
                            output.Write(bytes, 0, bytes.Length);
                            previous = value;
                            hasPrevious = true;
                        }

                        if (!cursors[minimumIndex].MoveNext())
                        {
                            cursors[minimumIndex].Dispose();
                            cursors.RemoveAt(minimumIndex);
                        }
                    }

                    output.Flush(flushToDisk: true);
                }

                UnityResDBAtomicFile.MoveFile(resDbRoot, tempPath, finalPath);
            }
            catch
            {
                DeleteTemporary(tempPath);
                throw;
            }
            finally
            {
                foreach (var cursor in cursors)
                {
                    cursor.Dispose();
                }
            }
        }

        private static FileStream OpenWrite(string path)
        {
            var parent = Path.GetDirectoryName(path) ?? throw new InvalidDataException(
                "External run path has no parent directory.");
            Directory.CreateDirectory(parent);
            return new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                StreamBufferSize,
                FileOptions.WriteThrough);
        }

        private static string CreateTempPath(string resDbRoot, string finalPath)
        {
            UnityResDBAtomicFile.RequireUnder(resDbRoot, finalPath, "external run");
            if (File.Exists(finalPath))
            {
                throw new IOException("Immutable external run already exists: " + finalPath);
            }

            var parent = Path.GetDirectoryName(finalPath) ?? throw new InvalidDataException(
                "External run path has no parent directory.");
            Directory.CreateDirectory(parent);
            return UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(parent, UnityResDBAtomicFile.CreateTemporaryFileName()),
                "external run temporary file");
        }

        private static void ValidateRecordBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > MaximumRecordBytes ||
                bytes[bytes.Length - 1] != (byte)'\n')
            {
                throw new InvalidDataException("External run record is missing, too large, or not LF terminated.");
            }
        }

        private static void DeleteTemporary(string path)
        {
            if (path == null || !File.Exists(path))
            {
                return;
            }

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

        private sealed class RunCursor<T> : IDisposable
        {
            private readonly UnityResDBExternalRunCodec<T> codec;
            private readonly StreamReader reader;
            private T previous;
            private bool hasPrevious;

            public RunCursor(string path, UnityResDBExternalRunCodec<T> codec)
            {
                this.codec = codec;
                reader = new StreamReader(
                    new FileStream(
                        path,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read,
                        StreamBufferSize,
                        FileOptions.SequentialScan),
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
                    detectEncodingFromByteOrderMarks: false,
                    StreamBufferSize);
            }

            public T Current { get; private set; }

            public bool MoveNext()
            {
                var line = reader.ReadLine();
                if (line == null)
                {
                    return false;
                }

                var bytes = Encoding.UTF8.GetBytes(line + "\n");
                ValidateRecordBytes(bytes);
                var value = codec.Parse(bytes);
                if (hasPrevious && codec.Compare(previous, value) >= 0)
                {
                    throw new InvalidDataException("External run input is not strictly ordered.");
                }

                previous = value;
                hasPrevious = true;
                Current = value;
                return true;
            }

            public void Dispose()
            {
                reader.Dispose();
            }
        }
    }
}
