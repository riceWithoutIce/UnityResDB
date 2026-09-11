using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeFixtureStorage
{
    public static void CreateImmutableLink(string sourcePath, string destinationPath)
    {
        var source = Path.GetFullPath(sourcePath);
        var destination = Path.GetFullPath(destinationPath);
        if (!File.Exists(source) || File.Exists(destination) ||
            !string.Equals(
                Path.GetPathRoot(source),
                Path.GetPathRoot(destination),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Representative fixture hard-link boundaries are invalid.");
        }

        Directory.CreateDirectory(
            Path.GetDirectoryName(destination) ??
            throw new InvalidOperationException("Hard-link destination has no parent."));
        if (!CreateHardLink(destination, source, IntPtr.Zero))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Representative fixture hard-link creation failed.");
        }
    }

#pragma warning disable SYSLIB1054
    [DllImport(
        "kernel32.dll",
        EntryPoint = "CreateHardLinkW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(
        string newFileName,
        string existingFileName,
        IntPtr securityAttributes);
#pragma warning restore SYSLIB1054
}
