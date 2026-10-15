using NUnit.Framework;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ProjectControlPresentationTests
    {
        private const string ProjectId = "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47";
        private const string CommandId = "730a5b9c-a411-421d-b3e0-d423eea38d03";
        private const string Generation = "10c8ba1f-5544-4652-a346-a34d77bd440b";

        [Test]
        public void ReadyServiceAndStoppedCoordinatorRemainSeparate()
        {
            var status = Status("none", "stopped", commandId: "");
            Assert.That(UnityResDBProjectPresentation.Service(
                "Service ready; first full index required", null, true), Does.Contain("Service ready"));
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, null, false, false),
                Does.Contain("尚未开始首次索引"));
            Assert.That(UnityResDBProjectPresentation.Index(status, null, null), Does.Contain("尚无可查询索引"));
        }

        [Test]
        public void RunningOwnerDoesNotProveReadyTransport()
        {
            Assert.That(UnityResDBProjectPresentation.Service("Running", null, true),
                Does.Contain("not confirmed"));
        }

        [Test]
        public void RetryResultUsesObservedReadinessAndFailure()
        {
            Assert.That(UnityResDBProjectPresentation.Service("Confirming query transport", null, true),
                Does.StartWith("Starting"));
            Assert.That(UnityResDBProjectPresentation.Service("Readiness failed", "pipe unavailable", true),
                Does.StartWith("Readiness failed"));
            Assert.That(UnityResDBProjectPresentation.Service("Service ready", null, true),
                Does.StartWith("Service ready"));
        }

        [Test]
        public void MissingObservationIsNotConfirmedBaselineAbsence()
        {
            Assert.That(UnityResDBProjectPresentation.Index(null, null, "Running"), Does.Contain("not confirmed"));
            Assert.That(UnityResDBProjectPresentation.Index(null, "status invalid", "Service ready; first full index required"),
                Does.Contain("not confirmed"));
            Assert.That(UnityResDBProjectPresentation.Index(null, null, "Service ready; first full index required"),
                Does.Contain("尚无可查询索引"));
        }

        [Test]
        public void CancelledRebuildKeepsPriorGenerationAndCounters()
        {
            var status = Status("cancelled", "idle", Generation, 7, 10);
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, null, false, false), Does.StartWith("Cancelled"));
            Assert.That(UnityResDBProjectPresentation.Index(status, null, "Running"), Does.Contain(Generation));
            Assert.That(UnityResDBProjectPresentation.Progress(status), Does.Contain("7 / 10 records"));
        }

        [Test]
        public void FailedRebuildKeepsPriorGenerationSeparate()
        {
            var status = Status("failed", "failed", Generation, 3, 10);
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, null, false, false), Does.StartWith("Failed"));
            Assert.That(UnityResDBProjectPresentation.Index(status, null, "Launch failed"), Does.Contain(Generation));
        }

        [Test]
        public void PublishedPendingIsRecoveryNotSuccess()
        {
            var status = Status("complete", "failed", Generation, publication: "published");
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, Command(), false, false),
                Does.Contain("索引已生效，任务待恢复"));
        }

        [Test]
        public void PublishedAcknowledgedButClaimNotRetiredIsNotComplete()
        {
            var status = Status("complete", "idle", Generation, publication: "published", completion: "completed");
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, Command(), false, false),
                Does.Contain("convergence pending"));
        }

        [Test]
        public void PublishedConvergedGenerationIsComplete()
        {
            var status = Status("complete", "idle", Generation, publication: "published", completion: "completed");
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, null, false, false),
                Does.StartWith("Full Rebuild 完成"));
        }

        [Test]
        public void PublishedCompletedButControlObservationFailedKeepsConvergenceUnconfirmed()
        {
            var status = Status("complete", "idle", Generation, publication: "published", completion: "completed");
            var unavailable = UnityResDBProjectPresentation.Operation(status, null, null, false, true);
            Assert.That(unavailable, Does.Contain("终态收敛未确认"));
            Assert.That(unavailable, Does.Not.Contain("Full Rebuild 完成"));
            Assert.That(UnityResDBProjectPresentation.Index(status, null, "Service ready"), Does.Contain(Generation));
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, null, false, false),
                Does.StartWith("Full Rebuild 完成"));
        }

        [Test]
        public void NewRequestDoesNotInheritOldTerminalSuccess()
        {
            var status = Status("complete", "idle", Generation, publication: "published", completion: "completed");
            var request = Command("56c1f1bb-705c-4e05-941d-cdb3c87ec93a");
            Assert.That(UnityResDBProjectPresentation.Operation(status, request, null, false, false),
                Does.Contain("queued; not yet admitted"));
        }

        [Test]
        public void MatchingClaimCancellationDoesNotRequireReadyOrStatus()
        {
            Assert.That(UnityResDBProjectPresentation.CancelReason(true, false, false, true, false, false), Is.Null);
            Assert.That(UnityResDBProjectPresentation.Operation(null, null, Command(), true, false),
                Does.Contain("取消请求已提交"));
        }

        [Test]
        public void CancelSubmissionIsNotTerminalCancellation()
        {
            var status = Status("building_candidate", "running", processed: 1, total: 10);
            Assert.That(UnityResDBProjectPresentation.Operation(status, null, Command(), true, false),
                Does.Contain("等待终态确认"));
            Assert.That(UnityResDBProjectPresentation.CancelReason(true, true, false, true, false, true),
                Does.Contain("取消请求已提交"));
        }

        [Test]
        public void IdleZeroProgressDoesNotInventDiscoveryOrPercentage()
        {
            var text = UnityResDBProjectPresentation.Progress(Status("none", "stopped", commandId: ""));
            Assert.That(text, Does.Not.Contain("Discovering"));
            Assert.That(text, Does.Contain("percentage unavailable"));
        }

        [Test]
        public void DisabledCancelExplainsSpecificRecoveryOrNoWorkReason()
        {
            Assert.That(UnityResDBProjectPresentation.CancelReason(true, false, false, false, false, false),
                Does.Contain("No running operation"));
            Assert.That(UnityResDBProjectPresentation.CancelReason(true, true, false, true, true, false),
                Does.Contain("Complete Published Command"));
        }

        private static UnityResDBExternalCommand Command(string id = CommandId)
        {
            return new UnityResDBExternalCommand(id, UnityResDBExternalCommandKind.FastFullRebuild,
                "2026-10-15T00:00:00Z", ProjectId, new string('a', 64), new string('b', 64),
                UnityResDBExternalControlProtocol.PackageVersion, UnityResDBExternalControlProtocol.CommandAuthority, 5000);
        }

        private static UnityResDBExternalServiceStatus Status(string phase, string service,
            string generation = "", long processed = 0, long total = 0,
            string publication = "not_published", string completion = "pending", string commandId = CommandId)
        {
            return new UnityResDBExternalServiceStatus(ProjectId, new string('a', 64), new string('b', 64),
                UnityResDBExternalControlProtocol.PackageVersion, service, phase, generation,
                generation.Length != 0, false, false, processed, total, 0, 0, 123456, 0, 0, 0,
                service == "failed" ? "retained initiating reason" : "", "2026-10-15T00:00:01Z",
                UnityResDBExternalControlProtocol.StatusSchemaV3, coveragePolicy: "", unityUpdateState: "unavailable",
                commandId: commandId, command: commandId.Length == 0 ? "" : "full_rebuild_v2",
                commandPublication: commandId.Length == 0 ? "none" : publication,
                commandCompletion: commandId.Length == 0 ? "none" : completion,
                commandGeneration: publication == "published" ? generation : "");
        }
    }
}
