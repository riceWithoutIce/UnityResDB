using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace RiceWithoutIce.ResDb.Scanner;

/// <summary>Reads NTFS directory entries with change times and file identities in a single listing.</summary>
internal sealed class WindowsDirectoryEntries : IDisposable
{
    private const uint FileListDirectory = 1;
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const int FileIdBothDirectoryInfo = 10;
    private const int FileIdBothDirectoryRestartInfo = 11;
    private const int ErrorNoMoreFiles = 18;
    private const int BufferSize = 64 * 1024;
    private const int FileNameOffset = 104;
    private readonly IntPtr buffer = Marshal.AllocHGlobal(BufferSize);

    public static uint? GetNtfsVolumeSerial(string root)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        // Local NTFS supplies the change time used to reject same-size writes that restore last-write time.
        string? driveRoot = Path.GetPathRoot(root);
        if (string.IsNullOrEmpty(driveRoot) || driveRoot.StartsWith("\\\\", StringComparison.Ordinal)
            || GetDriveType(driveRoot) != 3)
        {
            return null;
        }

        using SafeFileHandle directory = OpenDirectory(root);
        char[] fileSystemName = new char[32];
        if (directory.IsInvalid
            || !GetVolumeInformationByHandle(directory, IntPtr.Zero, 0, out uint serial, IntPtr.Zero, IntPtr.Zero, fileSystemName, (uint)fileSystemName.Length)
            || !fileSystemName.AsSpan(0, 5).SequenceEqual("NTFS\0"))
        {
            return null;
        }

        return serial;
    }

    public List<Entry>? Read(string path, uint volumeSerial, CancellationToken cancellation)
    {
        using SafeFileHandle directory = OpenDirectory(path);
        if (directory.IsInvalid)
        {
            return null;
        }

        int query = FileIdBothDirectoryRestartInfo;
        List<Entry> entries = new();
        while (GetFileInformationByHandleEx(directory, query, buffer, BufferSize))
        {
            cancellation.ThrowIfCancellationRequested();
            query = FileIdBothDirectoryInfo;
            int offset = 0;
            while (true)
            {
                IntPtr entry = IntPtr.Add(buffer, offset);
                // FILE_ID_BOTH_DIR_INFO has a variable length UTF-16 file name after the fixed fields.
                int next = Marshal.ReadInt32(entry, 0);
                int nameLength = Marshal.ReadInt32(entry, 60);
                int entrySize = next == 0 ? BufferSize - offset : next;
                if (entrySize < FileNameOffset || entrySize > BufferSize - offset
                    || nameLength <= 0 || nameLength > entrySize - FileNameOffset || nameLength % 2 != 0)
                {
                    return null;
                }

                string name = Marshal.PtrToStringUni(IntPtr.Add(entry, FileNameOffset), nameLength / 2)!;
                if (name is not ("." or ".."))
                {
                    FileAttributes attributes = (FileAttributes)Marshal.ReadInt32(entry, 56);
                    long changeTime = Marshal.ReadInt64(entry, 32);
                    long fileId = Marshal.ReadInt64(entry, 96);
                    MetaGuidCache.FileStamp? stamp = changeTime > 0 && fileId != 0
                        ? new MetaGuidCache.FileStamp(Marshal.ReadInt64(entry, 40), Marshal.ReadInt64(entry, 24), Marshal.ReadInt64(entry, 8), changeTime, fileId, volumeSerial)
                        : null;
                    entries.Add(new Entry(name, attributes, stamp));
                }

                if (next == 0)
                {
                    break;
                }
                offset += next;
            }
        }

        return Marshal.GetLastPInvokeError() == ErrorNoMoreFiles ? entries : null;
    }

    public void Dispose() => Marshal.FreeHGlobal(buffer);

    internal readonly record struct Entry(string Name, FileAttributes Attributes, MetaGuidCache.FileStamp? Stamp);

    private static SafeFileHandle OpenDirectory(string path)
    {
        string extendedPath = path.StartsWith("\\\\?\\", StringComparison.Ordinal) ? path : "\\\\?\\" + path;
        return CreateFile(extendedPath, FileListDirectory, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero);
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, IntPtr security, uint disposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", EntryPoint = "GetDriveTypeW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetDriveType(string root);

    [DllImport("kernel32.dll", EntryPoint = "GetVolumeInformationByHandleW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformationByHandle(SafeFileHandle file, IntPtr volumeName, uint volumeNameLength, out uint serial, IntPtr maximumComponentLength,
        IntPtr flags, [Out] char[] fileSystemName, uint fileSystemNameLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, IntPtr information, uint bufferSize);
}
