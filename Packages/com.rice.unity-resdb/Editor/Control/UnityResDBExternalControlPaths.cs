#nullable disable

#if RESDB_PROVIDER_VALIDATION_HARNESS

using System;
using System.IO;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBExternalControlPaths
    {
        public UnityResDBExternalControlPaths(
            string projectRoot,
            string resDbRootOverride = null)
        {
            ProjectRoot = Path.GetFullPath(projectRoot ?? throw new ArgumentNullException(nameof(projectRoot)))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(ProjectRoot);
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(ProjectRoot);
            ResDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "external control test override");
            ControlRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "control", "external-v1"),
                "external control root");
            RequestsRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "requests"),
                "external request root");
            ClaimsRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "claims"),
                "external claim root");
            AcksRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "acks"),
                "external acknowledgement root");
            StatusRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "status"),
                "external status root");
            ConfigurationPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "project.json"),
                "external project configuration");
            IndexRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "index.request.json"),
                "external index request");
            RunControlRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "run-control.request.json"),
                "external run-control request");
            CancelRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "cancel.request.json"),
                "external cancel request");
            ProfileActivationRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "execution-profile-activation.request.json"),
                "production profile activation request");
            ProfileActivationClaimPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ClaimsRoot, "execution-profile-activation.claim.json"),
                "production profile activation claim");
            ProfileActivationAckPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(AcksRoot, "execution-profile-activation.ack.json"),
                "production profile activation acknowledgement");
            ServiceStatusPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(StatusRoot, "project-service.json"),
                "external Project Service status");
            EditorSessionPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "editor-session.json"),
                "external Editor session");
        }

        public string ProjectRoot { get; }
        public string ResDbRoot { get; }
        public string ControlRoot { get; }
        public string RequestsRoot { get; }
        public string ClaimsRoot { get; }
        public string AcksRoot { get; }
        public string StatusRoot { get; }
        public string ConfigurationPath { get; }
        public string IndexRequestPath { get; }
        public string RunControlRequestPath { get; }
        public string CancelRequestPath { get; }
        public string ProfileActivationRequestPath { get; }
        public string ProfileActivationClaimPath { get; }
        public string ProfileActivationAckPath { get; }
        public string ServiceStatusPath { get; }
        public string EditorSessionPath { get; }

        public string GetRequestPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index: return IndexRequestPath;
                case UnityResDBExternalCommandSlot.RunControl: return RunControlRequestPath;
                case UnityResDBExternalCommandSlot.Cancel: return CancelRequestPath;
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public string GetClaimPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "index.claim.json"),
                        "external index claim");
                case UnityResDBExternalCommandSlot.RunControl:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "run-control.claim.json"),
                        "external run-control claim");
                case UnityResDBExternalCommandSlot.Cancel:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "cancel.claim.json"),
                        "external cancel claim");
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public string GetAckPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "index.ack.json"),
                        "external index acknowledgement");
                case UnityResDBExternalCommandSlot.RunControl:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "run-control.ack.json"),
                        "external run-control acknowledgement");
                case UnityResDBExternalCommandSlot.Cancel:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "cancel.ack.json"),
                        "external cancel acknowledgement");
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public void RequireSafe(string path, string description)
        {
            UnityResDBAtomicFile.RequireUnder(ResDbRoot, path, description);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, ProjectRoot, description);
        }
    }
}
#endif
