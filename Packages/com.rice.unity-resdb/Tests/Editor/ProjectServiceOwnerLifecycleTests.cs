using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ProjectServiceOwnerLifecycleTests
    {
        [Test]
        public void OwnerObservationClassifiesHistoricalAndUncertainIdentityWithoutWriting()
        {
            var root = Path.Combine(Path.GetTempPath(), "resdb-owner-tests", Guid.NewGuid().ToString("N"));
            RunWithCleanup(root, () => RunObservationControls(root),
                () => { if (Directory.Exists(root)) Directory.Delete(root, true); });
        }

        private static void RunWithCleanup(string root, Action run, Action cleanup)
        {
            Exception initiatingFailure = null;
            try { run(); }
            catch (Exception exception) { initiatingFailure = exception; }
            {
                try { cleanup(); }
                catch (Exception cleanupFailure)
                {
                    var actionable = new IOException(
                        "Owner test fixture retained at '" + root +
                        "'. After releasing fixture handles, remove this exact fixture directory and rerun the focused test.",
                        cleanupFailure);
                    if (initiatingFailure != null)
                        throw new AggregateException("Owner test failed and fixture cleanup also failed.",
                            initiatingFailure, actionable);
                    throw actionable;
                }
            }
            if (initiatingFailure != null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(initiatingFailure).Throw();
        }

        [Test]
        public void CleanupFailureRetainsInitiatingErrorAndActionableFixturePath()
        {
            var original = new InvalidOperationException("initiating assertion");
            var cleanup = new IOException("cleanup denied");
            var root = Path.Combine(Path.GetTempPath(), "resdb-owned-cleanup-control");
            try
            {
                RunWithCleanup(root, () => { throw original; }, () => { throw cleanup; });
                throw new InvalidOperationException("expected aggregate failure");
            }
            catch (AggregateException exception)
            {
                Require(ReferenceEquals(exception.InnerExceptions[0], original), "initiating exception lost");
                Require(ReferenceEquals(exception.InnerExceptions[1].InnerException, cleanup), "cleanup exception lost");
                Require(exception.InnerExceptions[1].Message.Contains(root) &&
                    exception.InnerExceptions[1].Message.Contains("remove this exact fixture directory"),
                    "cleanup path/action missing");
            }
        }

        // Also used by the task's isolated local harness against the production method.
        internal static void RunObservationControls(string root)
        {
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, "service-owner.json");
            using (var current = Process.GetCurrentProcess())
            {
                var executable = current.MainModule.FileName;
                var owner = new Dictionary<string, object>
                {
                    ["schema"] = "project-service-owner-v1", ["projectId"] = "project",
                    ["instanceId"] = "instance", ["processId"] = (long)current.Id,
                    ["processStartUtcTicks"] = current.StartTime.ToUniversalTime().Ticks,
                    ["launchId"] = Guid.NewGuid().ToString("D"),
                    ["heartbeatUtc"] = DateTimeOffset.UtcNow.ToString("O"),
                    ["heartbeatSequence"] = 0L, ["leaseState"] = "active"
                };
                Action<string, string, Func<int, Process>> check = (name, expected, find) =>
                {
                    var bytes = UnityResDBJson.Serialize(owner, appendLf: true);
                    File.WriteAllBytes(path, bytes);
                    var state = UnityResDBProjectServiceSupervisor.ObserveOwner(
                        root, path, executable, "project", "instance", out var error, find);
                    Require(state.ToString() == expected, name + ": " + state + "; " + error);
                    Require((state.ToString() == "Uncertain") == !string.IsNullOrEmpty(error), name + " diagnostic");
                    Require(Convert.ToBase64String(bytes) == Convert.ToBase64String(File.ReadAllBytes(path)), name + " changed descriptor");
                };
                check("current runtime", "Active", null);
                foreach (var heartbeat in new[] { "2026-11-05T00:00:00Z", "2026-11-05T00:00:00.1234567Z",
                    "2026-11-05T00:00:00+00:00", "2026-11-05T00:00:00.1234567+00:00" })
                {
                    owner["heartbeatUtc"] = heartbeat;
                    check("UTC heartbeat active " + heartbeat, "Active", null);
                    owner["leaseState"] = "stopped";
                    check("UTC heartbeat stopped " + heartbeat, "Absent", _ => { throw new Exception("historical PID inspected"); });
                    owner["leaseState"] = "active";
                }
                owner["leaseState"] = "stopped";
                owner["processStartUtcTicks"] = 1L;
                check("stopped reused PID without inspection", "Absent", _ => { throw new Exception("historical PID inspected"); });
                owner["leaseState"] = "active";
                check("active reused PID", "Absent", null);
                owner["processStartUtcTicks"] = current.StartTime.ToUniversalTime().Ticks;
                check("missing process", "Absent", _ => { throw new ArgumentException("missing"); });
                check("inaccessible process", "Uncertain", _ => { throw new System.ComponentModel.Win32Exception(5); });
                check("unknown process state", "Uncertain", _ => { throw new InvalidOperationException("unknown identity"); });
                using (var exited = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 0") { CreateNoWindow = true, UseShellExecute = false }))
                {
                    Require(exited.WaitForExit(10000), "owned exit fixture timeout");
                    check("exited process", "Absent", _ => exited);
                }
                var originalExecutable = executable;
                executable = Path.Combine(root, "wrong.exe");
                check("wrong executable", "Uncertain", null);
                executable = originalExecutable;
                owner["leaseState"] = "stopped";
                owner["projectId"] = "foreign";
                check("foreign stopped project", "Uncertain", null);
                owner["projectId"] = "project";
                owner["instanceId"] = "foreign";
                check("foreign stopped instance", "Uncertain", null);
                owner["instanceId"] = "instance";
                owner["heartbeatUtc"] = "invalid";
                check("malformed stopped heartbeat", "Uncertain", null);
                owner["heartbeatUtc"] = DateTimeOffset.UtcNow.ToString("O");
                owner["heartbeatSequence"] = -1L;
                check("malformed stopped sequence", "Uncertain", null);
                owner["heartbeatSequence"] = 0L;
                owner["processStartUtcTicks"] = long.MaxValue;
                check("malformed stopped start time", "Uncertain", null);
                owner["processStartUtcTicks"] = 1L;
                owner["launchId"] = "invalid";
                check("malformed stopped launch", "Uncertain", null);
                owner["launchId"] = Guid.NewGuid().ToString("D");
                owner["extra"] = "invalid";
                check("extra stopped member", "Uncertain", null);
                File.Delete(path);
                Require(UnityResDBProjectServiceSupervisor.ObserveOwner(root, path, executable,
                    "project", "instance", out var absentError).ToString() == "Absent" && absentError == null,
                    "missing descriptor");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

#if RESDB_OWNER_LOCAL_CHECK
        // Tools~ is a separate .NET graph, so these actual lease controls are compiled
        // only by the local harness, never referenced by the Unity Editor assembly.
        internal static void RunLeaseControls(string root)
        {
            foreach (var name in new[] { "Assets", "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(root, name));
            var paths = Rice.UnityResDB.ProjectService.ProjectServicePaths.Production(root);
            var stateRoot = paths.RunRoot;
            var ownerPath = Path.Combine(stateRoot, "service-owner.json");
            Action contend = () =>
            {
                var before = File.ReadAllBytes(ownerPath);
                try
                {
                    using var unexpected = Rice.UnityResDB.ProjectService.ProjectServiceLease.Acquire(
                        paths, stateRoot, "project", "instance", DateTimeOffset.UtcNow);
                    throw new InvalidOperationException("second lease admitted");
                }
                catch (Rice.UnityResDB.ProjectService.ProjectServiceContractException e)
                { Require(e.Code == "service_lease_unavailable", "unexpected contention error: " + e.Code); }
                Require(Convert.ToBase64String(before) == Convert.ToBase64String(File.ReadAllBytes(ownerPath)),
                    "contention overwrote owner");
            };
            string stoppedLaunch;
            using (var first = Rice.UnityResDB.ProjectService.ProjectServiceLease.Acquire(
                paths, stateRoot, "project", "instance", DateTimeOffset.UtcNow))
            {
                contend();
                var stopped = first.Descriptor with { LeaseState = "stopped" };
                Rice.UnityResDB.ProjectService.ProjectServiceLease.WriteStaleOwnerForContract(paths, stateRoot, stopped);
                using (var current = Process.GetCurrentProcess())
                    Require(UnityResDBProjectServiceSupervisor.ObserveOwner(root, ownerPath,
                        current.MainModule.FileName, "project", "instance", out var error).ToString() == "Absent" && error == null,
                        "stopped-before-release observation");
                contend();
                stoppedLaunch = stopped.LaunchId;
            }
            Require(Rice.UnityResDB.ProjectService.ProjectServiceLease.ReadOwner(stateRoot).LeaseState == "stopped",
                "disposal did not retain stopped descriptor");
            using (var successor = Rice.UnityResDB.ProjectService.ProjectServiceLease.Acquire(
                paths, stateRoot, "project", "instance", DateTimeOffset.UtcNow))
            {
                Require(successor.PreviousOwner.LaunchId == stoppedLaunch &&
                    successor.PreviousOwner.LeaseState == "stopped" && !successor.RecoveredStaleOwner,
                    "stopped predecessor evidence lost");
                successor.Heartbeat(successor.Descriptor.HeartbeatUtc.AddSeconds(1));
                Require(successor.Descriptor.HeartbeatSequence == 1, "heartbeat regression");
            }
            var previous = Rice.UnityResDB.ProjectService.ProjectServiceLease.ReadOwner(stateRoot) with
            { LeaseState = "active", ProcessStartUtcTicks = 1 };
            Rice.UnityResDB.ProjectService.ProjectServiceLease.WriteStaleOwnerForContract(paths, stateRoot, previous);
            using (var recovered = Rice.UnityResDB.ProjectService.ProjectServiceLease.Acquire(
                paths, stateRoot, "project", "instance", DateTimeOffset.UtcNow))
                Require(recovered.RecoveredStaleOwner && recovered.PreviousOwner == previous,
                    "active predecessor evidence lost");
            // A free lock is insufficient authority to replace foreign owner evidence.
            previous = Rice.UnityResDB.ProjectService.ProjectServiceLease.ReadOwner(stateRoot) with { ProjectId = "foreign" };
            Rice.UnityResDB.ProjectService.ProjectServiceLease.WriteStaleOwnerForContract(paths, stateRoot, previous);
            var foreignBytes = File.ReadAllBytes(ownerPath);
            try
            {
                using var unexpected = Rice.UnityResDB.ProjectService.ProjectServiceLease.Acquire(
                    paths, stateRoot, "project", "instance", DateTimeOffset.UtcNow);
                throw new InvalidOperationException("foreign owner overwritten");
            }
            catch (Rice.UnityResDB.ProjectService.ProjectServiceContractException e)
            { Require(e.Code == "service_owner_identity_mismatch", "unexpected foreign error"); }
            Require(Convert.ToBase64String(foreignBytes) == Convert.ToBase64String(File.ReadAllBytes(ownerPath)),
                "foreign descriptor bytes changed");
            // Prove the failed acquisition released its handle; retain fixture bytes for review.
            using (new FileStream(Path.Combine(stateRoot, "service.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }
#endif
    }
}
