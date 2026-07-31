using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine.Profiling;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBBuildPolicy
    {
        public const int PolicySchemaVersion = 1;

        private const long GiB = 1024L * 1024L * 1024L;
        private const long MiB = 1024L * 1024L;

        private UnityResDBBuildPolicy(
            long maximumWorkingSetBytes,
            long maximumWorkingSetGrowthBytes,
            long maximumPrivateBytes,
            long maximumPrivateGrowthBytes,
            long maximumManagedGrowthBytes,
            long maximumUnityAllocatedGrowthBytes,
            long minimumAvailableSystemBytes,
            int maintenanceAssetInterval,
            int runRecordLimit,
            long runByteLimit,
            int mergeFanIn,
            int dependencyRecordLimit,
            long dependencyByteLimit)
        {
            MaximumWorkingSetBytes = maximumWorkingSetBytes;
            MaximumWorkingSetGrowthBytes = maximumWorkingSetGrowthBytes;
            MaximumPrivateBytes = maximumPrivateBytes;
            MaximumPrivateGrowthBytes = maximumPrivateGrowthBytes;
            MaximumManagedGrowthBytes = maximumManagedGrowthBytes;
            MaximumUnityAllocatedGrowthBytes = maximumUnityAllocatedGrowthBytes;
            MinimumAvailableSystemBytes = minimumAvailableSystemBytes;
            MaintenanceAssetInterval = maintenanceAssetInterval;
            RunRecordLimit = runRecordLimit;
            RunByteLimit = runByteLimit;
            MergeFanIn = mergeFanIn;
            DependencyRecordLimit = dependencyRecordLimit;
            DependencyByteLimit = dependencyByteLimit;
        }

        public long MaximumWorkingSetBytes { get; }

        public long MaximumWorkingSetGrowthBytes { get; }

        public long MaximumPrivateBytes { get; }

        public long MaximumPrivateGrowthBytes { get; }

        public long MaximumManagedGrowthBytes { get; }

        public long MaximumUnityAllocatedGrowthBytes { get; }

        public long MinimumAvailableSystemBytes { get; }

        public int MaintenanceAssetInterval { get; }

        public int RunRecordLimit { get; }

        public long RunByteLimit { get; }

        public int MergeFanIn { get; }

        public int DependencyRecordLimit { get; }

        public long DependencyByteLimit { get; }

        public static UnityResDBBuildPolicy Load(string projectRoot)
        {
            var defaults = CreateDefault();
            var resDbRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            var path = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "control", "resource-policy.json"),
                "resource policy");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                projectRoot,
                "resource policy");
            if (!File.Exists(path))
            {
                return defaults;
            }

            var root = UnityResDBProtocol.ParseCanonicalObject(
                File.ReadAllBytes(path),
                "resource_policy");
            UnityResDBJson.RequireExactMembers(
                root,
                "resource_policy",
                "dependency_byte_limit",
                "dependency_record_limit",
                "maintenance_asset_interval",
                "maximum_managed_growth_bytes",
                "maximum_private_bytes",
                "maximum_private_growth_bytes",
                "maximum_unity_allocated_growth_bytes",
                "maximum_working_set_bytes",
                "maximum_working_set_growth_bytes",
                "merge_fan_in",
                "minimum_available_system_bytes",
                "policy_schema_version",
                "run_byte_limit",
                "run_record_limit");
            UnityResDBProtocol.RequireConstant(
                root,
                "policy_schema_version",
                PolicySchemaVersion,
                "resource_policy");
            return new UnityResDBBuildPolicy(
                RequirePositive(root, "maximum_working_set_bytes"),
                RequirePositive(root, "maximum_working_set_growth_bytes"),
                RequirePositive(root, "maximum_private_bytes"),
                RequirePositive(root, "maximum_private_growth_bytes"),
                RequirePositive(root, "maximum_managed_growth_bytes"),
                RequirePositive(root, "maximum_unity_allocated_growth_bytes"),
                RequirePositive(root, "minimum_available_system_bytes"),
                RequirePositiveInt(root, "maintenance_asset_interval"),
                RequirePositiveInt(root, "run_record_limit"),
                RequirePositive(root, "run_byte_limit"),
                RequireRange(root, "merge_fan_in", 2, 64),
                RequirePositiveInt(root, "dependency_record_limit"),
                RequirePositive(root, "dependency_byte_limit"));
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("dependency_byte_limit", DependencyByteLimit),
                UnityResDBJson.Member("dependency_record_limit", DependencyRecordLimit),
                UnityResDBJson.Member("maintenance_asset_interval", MaintenanceAssetInterval),
                UnityResDBJson.Member("maximum_managed_growth_bytes", MaximumManagedGrowthBytes),
                UnityResDBJson.Member("maximum_private_bytes", MaximumPrivateBytes),
                UnityResDBJson.Member("maximum_private_growth_bytes", MaximumPrivateGrowthBytes),
                UnityResDBJson.Member(
                    "maximum_unity_allocated_growth_bytes",
                    MaximumUnityAllocatedGrowthBytes),
                UnityResDBJson.Member("maximum_working_set_bytes", MaximumWorkingSetBytes),
                UnityResDBJson.Member(
                    "maximum_working_set_growth_bytes",
                    MaximumWorkingSetGrowthBytes),
                UnityResDBJson.Member("merge_fan_in", MergeFanIn),
                UnityResDBJson.Member("minimum_available_system_bytes", MinimumAvailableSystemBytes),
                UnityResDBJson.Member("policy_schema_version", PolicySchemaVersion),
                UnityResDBJson.Member("run_byte_limit", RunByteLimit),
                UnityResDBJson.Member("run_record_limit", RunRecordLimit));
        }

        internal static UnityResDBBuildPolicy CreateForTests(
            long maximumWorkingSetBytes,
            long maximumWorkingSetGrowthBytes,
            long maximumManagedGrowthBytes,
            long minimumAvailableSystemBytes,
            int maintenanceAssetInterval = 64,
            int runRecordLimit = 4096,
            long runByteLimit = 8L * MiB,
            int mergeFanIn = 16,
            int dependencyRecordLimit = 4096,
            long dependencyByteLimit = 8L * MiB,
            long? maximumPrivateBytes = null,
            long? maximumPrivateGrowthBytes = null,
            long? maximumUnityAllocatedGrowthBytes = null)
        {
            return new UnityResDBBuildPolicy(
                maximumWorkingSetBytes,
                maximumWorkingSetGrowthBytes,
                maximumPrivateBytes ?? maximumWorkingSetBytes,
                maximumPrivateGrowthBytes ?? maximumWorkingSetGrowthBytes,
                maximumManagedGrowthBytes,
                maximumUnityAllocatedGrowthBytes ?? maximumManagedGrowthBytes,
                minimumAvailableSystemBytes,
                maintenanceAssetInterval,
                runRecordLimit,
                runByteLimit,
                mergeFanIn,
                dependencyRecordLimit,
                dependencyByteLimit);
        }

        private static UnityResDBBuildPolicy CreateDefault()
        {
            return new UnityResDBBuildPolicy(
                8L * GiB,
                1L * GiB,
                8L * GiB,
                1L * GiB,
                512L * MiB,
                512L * MiB,
                4L * GiB,
                64,
                4096,
                8L * MiB,
                16,
                4096,
                8L * MiB);
        }

        private static long RequirePositive(IDictionary<string, object> root, string member)
        {
            var value = UnityResDBJson.RequireInteger(root, member, "resource_policy");
            if (value <= 0)
            {
                throw new InvalidDataException("resource_policy." + member + " must be positive.");
            }

            return value;
        }

        private static int RequirePositiveInt(IDictionary<string, object> root, string member)
        {
            var value = RequirePositive(root, member);
            if (value > int.MaxValue)
            {
                throw new InvalidDataException("resource_policy." + member + " is too large.");
            }

            return (int)value;
        }

        private static int RequireRange(
            IDictionary<string, object> root,
            string member,
            int minimum,
            int maximum)
        {
            var value = RequirePositiveInt(root, member);
            if (value < minimum || value > maximum)
            {
                throw new InvalidDataException(
                    "resource_policy." + member + " must be between " + minimum + " and " + maximum + ".");
            }

            return value;
        }
    }

    internal sealed class UnityResDBResourceSample
    {
        public UnityResDBResourceSample(
            long workingSetBytes,
            long privateBytes,
            long managedBytes,
            long unityAllocatedBytes,
            long availableSystemBytes)
        {
            WorkingSetBytes = workingSetBytes;
            PrivateBytes = privateBytes;
            ManagedBytes = managedBytes;
            UnityAllocatedBytes = unityAllocatedBytes;
            AvailableSystemBytes = availableSystemBytes;
        }

        public long WorkingSetBytes { get; }

        public long PrivateBytes { get; }

        public long ManagedBytes { get; }

        public long UnityAllocatedBytes { get; }

        public long AvailableSystemBytes { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("available_system_bytes", AvailableSystemBytes),
                UnityResDBJson.Member("managed_bytes", ManagedBytes),
                UnityResDBJson.Member("private_bytes", PrivateBytes),
                UnityResDBJson.Member("unity_allocated_bytes", UnityAllocatedBytes),
                UnityResDBJson.Member("working_set_bytes", WorkingSetBytes));
        }
    }

    internal interface IUnityResDBResourceTelemetry
    {
        UnityResDBResourceSample Capture();
    }

    internal struct UnityResDBProcessMemorySample
    {
        public UnityResDBProcessMemorySample(long workingSetBytes, long privateBytes)
        {
            WorkingSetBytes = workingSetBytes;
            PrivateBytes = privateBytes;
        }

        public long WorkingSetBytes { get; }

        public long PrivateBytes { get; }
    }

    internal static class UnityResDBProcessMemory
    {
        public static UnityResDBProcessMemorySample Capture(Process process)
        {
            if (process == null)
            {
                throw new ArgumentNullException(nameof(process));
            }

#if UNITY_EDITOR_WIN
            if (TryCaptureNative(process.Handle, out var native))
            {
                return native;
            }
#endif

            process.Refresh();
            var managed = new UnityResDBProcessMemorySample(
                process.WorkingSet64,
                process.PrivateMemorySize64);
            if (managed.WorkingSetBytes <= 0L || managed.PrivateBytes <= 0L)
            {
                throw new InvalidOperationException(
                    "Unity process memory telemetry returned a non-positive working set or " +
                    "private-byte value.");
            }

            return managed;
        }

#if UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct ProcessMemoryCountersEx
        {
            public uint Size;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
            public UIntPtr PrivateUsage;
        }

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessMemoryInfo(
            IntPtr process,
            ref ProcessMemoryCountersEx counters,
            uint size);

        private static bool TryCaptureNative(
            IntPtr process,
            out UnityResDBProcessMemorySample sample)
        {
            var counters = new ProcessMemoryCountersEx
            {
                Size = (uint)Marshal.SizeOf(typeof(ProcessMemoryCountersEx))
            };
            if (!GetProcessMemoryInfo(process, ref counters, counters.Size))
            {
                sample = default(UnityResDBProcessMemorySample);
                return false;
            }

            var workingSetBytes = ToInt64(counters.WorkingSetSize);
            var privateBytes = ToInt64(counters.PrivateUsage);
            if (workingSetBytes <= 0L || privateBytes <= 0L)
            {
                sample = default(UnityResDBProcessMemorySample);
                return false;
            }

            sample = new UnityResDBProcessMemorySample(workingSetBytes, privateBytes);
            return true;
        }

        private static long ToInt64(UIntPtr value)
        {
            var raw = UIntPtr.Size == sizeof(ulong)
                ? value.ToUInt64()
                : value.ToUInt32();
            return raw > (ulong)long.MaxValue ? long.MaxValue : (long)raw;
        }
#endif
    }

    internal sealed class UnityResDBResourceTelemetry : IUnityResDBResourceTelemetry
    {
        public UnityResDBResourceSample Capture()
        {
            using (var process = Process.GetCurrentProcess())
            {
                var memory = UnityResDBProcessMemory.Capture(process);
                return new UnityResDBResourceSample(
                    memory.WorkingSetBytes,
                    memory.PrivateBytes,
                    GC.GetTotalMemory(forceFullCollection: false),
                    Profiler.GetTotalAllocatedMemoryLong(),
                    UnityResDBSystemMemory.GetAvailablePhysicalBytes());
            }
        }
    }

    internal sealed class UnityResDBResourceLimitException : InvalidOperationException
    {
        public UnityResDBResourceLimitException(string reason, string operation)
            : base("resource_limit: " + reason + " before or after " + operation + ".")
        {
            Reason = reason;
            Operation = operation;
        }

        public string Reason { get; }

        public string Operation { get; }
    }

    internal sealed class UnityResDBResourceGuard
    {
        private readonly UnityResDBBuildPolicy policy;
        private readonly string projectRoot;
        private readonly string resDbRoot;
        private readonly IUnityResDBResourceTelemetry telemetry;

        public UnityResDBResourceGuard(
            string projectRoot,
            string resDbRoot,
            UnityResDBBuildPolicy policy,
            IUnityResDBResourceTelemetry telemetry = null)
        {
            this.projectRoot = Path.GetFullPath(projectRoot ?? throw new ArgumentNullException(nameof(projectRoot)));
            this.resDbRoot = Path.GetFullPath(resDbRoot ?? throw new ArgumentNullException(nameof(resDbRoot)));
            this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
            this.telemetry = telemetry ?? new UnityResDBResourceTelemetry();
            Baseline = this.telemetry.Capture();
            Peak = Baseline;
        }

        public UnityResDBResourceSample Baseline { get; }

        public UnityResDBResourceSample Current { get; private set; }

        public UnityResDBResourceSample Peak { get; private set; }

        public void Check(string phase, string operation)
        {
            Current = telemetry.Capture();
            Peak = new UnityResDBResourceSample(
                Math.Max(Peak.WorkingSetBytes, Current.WorkingSetBytes),
                Math.Max(Peak.PrivateBytes, Current.PrivateBytes),
                Math.Max(Peak.ManagedBytes, Current.ManagedBytes),
                Math.Max(Peak.UnityAllocatedBytes, Current.UnityAllocatedBytes),
                Peak.AvailableSystemBytes < 0
                    ? Current.AvailableSystemBytes
                    : Current.AvailableSystemBytes < 0
                        ? Peak.AvailableSystemBytes
                        : Math.Min(Peak.AvailableSystemBytes, Current.AvailableSystemBytes));

            string reason = null;
            if (Current.WorkingSetBytes >= policy.MaximumWorkingSetBytes)
            {
                reason = "working_set_absolute";
            }
            else if (Current.PrivateBytes >= policy.MaximumPrivateBytes)
            {
                reason = "private_bytes_absolute";
            }
            else if (Current.WorkingSetBytes - Baseline.WorkingSetBytes >=
                policy.MaximumWorkingSetGrowthBytes)
            {
                reason = "working_set_growth";
            }
            else if (Current.PrivateBytes - Baseline.PrivateBytes >=
                policy.MaximumPrivateGrowthBytes)
            {
                reason = "private_bytes_growth";
            }
            else if (Current.ManagedBytes - Baseline.ManagedBytes >= policy.MaximumManagedGrowthBytes)
            {
                reason = "managed_growth";
            }
            else if (Current.UnityAllocatedBytes - Baseline.UnityAllocatedBytes >=
                policy.MaximumUnityAllocatedGrowthBytes)
            {
                reason = "unity_allocated_growth";
            }
            else if (Current.AvailableSystemBytes >= 0 &&
                Current.AvailableSystemBytes <= policy.MinimumAvailableSystemBytes)
            {
                reason = "available_system_memory";
            }

            if (reason == null)
            {
                return;
            }

            WriteStatus(reason, phase, operation);
            throw new UnityResDBResourceLimitException(reason, operation);
        }

        public void Stop(string reason, string phase, string operation)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("Resource stop reason is required.", nameof(reason));
            }

            Current = telemetry.Capture();
            Peak = new UnityResDBResourceSample(
                Math.Max(Peak.WorkingSetBytes, Current.WorkingSetBytes),
                Math.Max(Peak.PrivateBytes, Current.PrivateBytes),
                Math.Max(Peak.ManagedBytes, Current.ManagedBytes),
                Math.Max(Peak.UnityAllocatedBytes, Current.UnityAllocatedBytes),
                Current.AvailableSystemBytes);
            WriteStatus(reason, phase, operation);
            throw new UnityResDBResourceLimitException(reason, operation);
        }

        public void ClearStatus()
        {
            var path = GetStatusPath();
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, projectRoot, "resource limit status");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public static void ClearStatus(string projectRoot, string resDbRootOverride = null)
        {
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            var root = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB test override");
            var path = UnityResDBAtomicFile.RequireUnder(
                root,
                Path.Combine(root, "control", "resource-limit.json"),
                "resource limit status");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                projectRoot,
                "resource limit status");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private void WriteStatus(string reason, string phase, string operation)
        {
            var path = GetStatusPath();
            var bytes = UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("baseline", Baseline.ToJsonObject()),
                    UnityResDBJson.Member("current", Current.ToJsonObject()),
                    UnityResDBJson.Member("operation", operation),
                    UnityResDBJson.Member("peak", Peak.ToJsonObject()),
                    UnityResDBJson.Member("phase", phase),
                    UnityResDBJson.Member("policy", policy.ToJsonObject()),
                    UnityResDBJson.Member("reason", reason),
                    UnityResDBJson.Member("status", "resource_limit"),
                    UnityResDBJson.Member("status_schema_version", 1),
                    UnityResDBJson.Member(
                        "stopped_utc",
                        DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"))),
                appendLf: true);
            var parent = Path.GetDirectoryName(path);
            Directory.CreateDirectory(parent);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(parent, projectRoot, "resource limit status");
            if (File.Exists(path))
            {
                UnityResDBAtomicFile.Replace(resDbRoot, path, bytes);
            }
            else
            {
                UnityResDBAtomicFile.WriteNew(resDbRoot, path, bytes);
            }
        }

        private string GetStatusPath()
        {
            return UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "control", "resource-limit.json"),
                "resource limit status");
        }
    }

    internal static class UnityResDBSystemMemory
    {
#if UNITY_EDITOR_WIN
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

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
#endif

        public static long GetAvailablePhysicalBytes()
        {
#if UNITY_EDITOR_WIN
            var status = new MemoryStatusEx
            {
                Length = (uint)Marshal.SizeOf(typeof(MemoryStatusEx))
            };
            if (GlobalMemoryStatusEx(ref status) && status.AvailablePhysical <= long.MaxValue)
            {
                return (long)status.AvailablePhysical;
            }
#endif
            return -1;
        }
    }
}
