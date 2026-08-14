using System.Runtime.InteropServices;

namespace Rice.UnityResDB.StableReader;

internal sealed record PhysicalMemory(ulong TotalPhysical, ulong AvailablePhysical);

internal static class SystemMemory
{
    public static bool TryCapture(out PhysicalMemory? value)
    {
        if (!OperatingSystem.IsWindows())
        {
            value = null;
            return false;
        }

        var status = new MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };
        if (!GlobalMemoryStatusEx(ref status))
        {
            value = null;
            return false;
        }

        value = new PhysicalMemory(status.TotalPhysical, status.AvailablePhysical);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
