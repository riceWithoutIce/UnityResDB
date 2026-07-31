using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.StableReader;

internal static class WindowsFileIdentity
{
    private const int ErrorInvalidFunction = 1;
    private const int ErrorNotSupported = 50;
    private const int ErrorInvalidParameter = 87;

    public static FileSignature CaptureHandle(SafeFileHandle handle)
    {
        var basic = GetBasicInformation(handle);
        var standard = GetStandardInformation(handle);
        var identity = GetIdentityInformation(handle);

        return new FileSignature(
            FileIdentityStrength.Strong,
            identity.VolumeSerialNumber,
            identity.FileId.ToHexString(),
            standard.EndOfFile,
            basic.CreationTime,
            basic.LastWriteTime,
            basic.ChangeTime,
            standard.DeletePending != 0);
    }

    public static FileSignature CapturePath(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            1,
            FileOptions.None);
        return CaptureHandle(stream.SafeFileHandle);
    }

    public static FileSignature CaptureWeakPath(string path)
    {
        var information = new FileInfo(path);
        information.Refresh();
        if (!information.Exists)
        {
            throw new FileNotFoundException("The current path no longer exists.", path);
        }

        return new FileSignature(
            FileIdentityStrength.Weak,
            null,
            null,
            information.Length,
            information.CreationTimeUtc.Ticks,
            information.LastWriteTimeUtc.Ticks,
            information.LastWriteTimeUtc.Ticks,
            false);
    }

    private static FileBasicInformation GetBasicInformation(SafeFileHandle handle)
    {
        if (GetFileBasicInformation(
            handle,
            FileInfoByHandleClass.FileBasicInfo,
            out var information,
            (uint)Marshal.SizeOf<FileBasicInformation>()))
        {
            return information;
        }

        throw CreateInformationException("FileBasicInfo");
    }

    private static FileStandardInformation GetStandardInformation(SafeFileHandle handle)
    {
        if (GetFileStandardInformation(
            handle,
            FileInfoByHandleClass.FileStandardInfo,
            out var information,
            (uint)Marshal.SizeOf<FileStandardInformation>()))
        {
            return information;
        }

        throw CreateInformationException("FileStandardInfo");
    }

    private static FileIdInformation GetIdentityInformation(SafeFileHandle handle)
    {
        if (GetFileIdentityInformation(
            handle,
            FileInfoByHandleClass.FileIdInfo,
            out var information,
            (uint)Marshal.SizeOf<FileIdInformation>()))
        {
            return information;
        }

        throw CreateInformationException("FileIdInfo");
    }

    private static Exception CreateInformationException(string informationClass)
    {
        var error = Marshal.GetLastPInvokeError();
        if (error is ErrorInvalidFunction or ErrorNotSupported or ErrorInvalidParameter)
        {
            return new WeakIdentityUnavailableException(
                $"The filesystem does not expose {informationClass} (Win32 {error}).");
        }

        return new Win32Exception(
            error,
            $"GetFileInformationByHandleEx({informationClass}) failed.");
    }

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileBasicInformation(
        SafeFileHandle file,
        FileInfoByHandleClass informationClass,
        out FileBasicInformation information,
        uint bufferSize);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileStandardInformation(
        SafeFileHandle file,
        FileInfoByHandleClass informationClass,
        out FileStandardInformation information,
        uint bufferSize);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileIdentityInformation(
        SafeFileHandle file,
        FileInfoByHandleClass informationClass,
        out FileIdInformation information,
        uint bufferSize);

    private enum FileInfoByHandleClass
    {
        FileBasicInfo = 0,
        FileStandardInfo = 1,
        FileIdInfo = 18
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileBasicInformation
    {
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public long ChangeTime;
        public uint FileAttributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileStandardInformation
    {
        public long AllocationSize;
        public long EndOfFile;
        public uint NumberOfLinks;
        public byte DeletePending;
        public byte Directory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdInformation
    {
        public ulong VolumeSerialNumber;
        public FileId128 FileId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileId128
    {
        public ulong Low;
        public ulong High;

        public readonly string ToHexString()
        {
            return High.ToString("x16", System.Globalization.CultureInfo.InvariantCulture) +
                Low.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
