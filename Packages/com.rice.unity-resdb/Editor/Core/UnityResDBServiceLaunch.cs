#nullable disable

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBServiceLaunchDecision
    {
        Stopped,
        ReuseOwner,
        WaitingForRecovery,
        WaitingForOwnerBeforeRecovery,
        RecoveryFailed,
        LaunchOrdinary,
        LaunchRecovery
    }

    internal sealed class UnityResDBServiceLaunchDisposition
    {
        public bool RecoveryRequested { get; private set; }

        public string RecoveryFailure { get; private set; }

        public void RequestRecovery()
        {
            RecoveryRequested = true;
            RecoveryFailure = null;
        }

        public UnityResDBServiceLaunchDecision Evaluate(
            bool publishedRecoveryRequired,
            bool ownerActive,
            bool launchedChildActive,
            bool ordinaryStartEligible,
            bool readinessRequested)
        {
            if (ownerActive || launchedChildActive)
            {
                return publishedRecoveryRequired && RecoveryRequested
                    ? UnityResDBServiceLaunchDecision.WaitingForOwnerBeforeRecovery
                    : UnityResDBServiceLaunchDecision.ReuseOwner;
            }

            if (publishedRecoveryRequired)
            {
                if (RecoveryRequested)
                {
                    return UnityResDBServiceLaunchDecision.LaunchRecovery;
                }
                return string.IsNullOrEmpty(RecoveryFailure)
                    ? UnityResDBServiceLaunchDecision.WaitingForRecovery
                    : UnityResDBServiceLaunchDecision.RecoveryFailed;
            }

            if (RecoveryRequested)
            {
                return UnityResDBServiceLaunchDecision.WaitingForRecovery;
            }

            return ordinaryStartEligible || readinessRequested
                ? UnityResDBServiceLaunchDecision.LaunchOrdinary
                : UnityResDBServiceLaunchDecision.Stopped;
        }

        public void MarkRecoveryLaunchStarted()
        {
            if (!RecoveryRequested)
            {
                throw new InvalidOperationException(
                    "Published-command recovery launch has no explicit request.");
            }
            RecoveryRequested = false;
            RecoveryFailure = null;
        }

        public void RecordRecoveryFailure(string error)
        {
            RecoveryRequested = false;
            RecoveryFailure = string.IsNullOrWhiteSpace(error)
                ? "Published-command recovery failed without a diagnostic."
                : error;
        }

        public void ObserveRecoveryCompleted()
        {
            RecoveryRequested = false;
            RecoveryFailure = null;
        }
    }

    internal sealed class UnityResDBServiceChildCompletion
    {
        public UnityResDBServiceChildCompletion(
            int exitCode,
            string standardError,
            string diagnostic)
        {
            ExitCode = exitCode;
            StandardError = standardError;
            Diagnostic = diagnostic;
        }

        public int ExitCode { get; }

        public string StandardError { get; }

        public string Diagnostic { get; }
    }

    internal sealed class UnityResDBServiceChildProcess : IDisposable
    {
        public const int MaximumStandardErrorBytes = 8 * 1024;

        private readonly Process process;
        private readonly Task<string> standardErrorDrain;
        private readonly string action;

        private UnityResDBServiceChildProcess(
            Process process,
            Task<string> standardErrorDrain,
            bool recovery)
        {
            this.process = process;
            this.standardErrorDrain = standardErrorDrain;
            IsRecovery = recovery;
            action = recovery ? "published-command recovery" : "ordinary service";
            ProcessId = process.Id;
            ProcessStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
        }

        public int ProcessId { get; }

        public long ProcessStartUtcTicks { get; }

        public bool IsRecovery { get; }

        public static UnityResDBServiceChildProcess Start(
            string executablePath,
            UnityResDBServiceCommandOptions options,
            string workingDirectory)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                throw new ArgumentException("Service executable path is required.", nameof(executablePath));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (string.IsNullOrWhiteSpace(workingDirectory))
            {
                throw new ArgumentException("Service working directory is required.", nameof(workingDirectory));
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(executablePath),
                Arguments = options.ToCommandLine(),
                WorkingDirectory = Path.GetFullPath(workingDirectory),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardError = true
            };
            var process = Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException(
                    "The project-local Project Service process was not created.");
            }

            try
            {
                return new UnityResDBServiceChildProcess(
                    process,
                    DrainStandardErrorAsync(process.StandardError),
                    options.RecoverPublishedCommand);
            }
            catch
            {
                process.Dispose();
                throw;
            }
        }

        public bool IsRunning
        {
            get
            {
                return !process.HasExited;
            }
        }

        public bool TryObserveCompletion(out UnityResDBServiceChildCompletion completion)
        {
            completion = null;
            if (!process.HasExited || !standardErrorDrain.IsCompleted)
            {
                return false;
            }

            var standardError = standardErrorDrain.GetAwaiter().GetResult();
            var exitCode = process.ExitCode;
            var diagnostic = "Project Service " + action + " launch PID " + ProcessId +
                " exited with code " + exitCode + ".";
            if (!string.IsNullOrWhiteSpace(standardError))
            {
                diagnostic += " stderr: " + standardError.Trim();
            }
            completion = new UnityResDBServiceChildCompletion(
                exitCode,
                standardError,
                diagnostic);
            return true;
        }

        public void Dispose()
        {
            process.Dispose();
        }

        private static async Task<string> DrainStandardErrorAsync(StreamReader reader)
        {
            var retained = new StringBuilder();
            var retainedBytes = 0;
            var truncated = false;
            var buffer = new char[1024];
            while (true)
            {
                var read = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }
                if (retainedBytes >= MaximumStandardErrorBytes)
                {
                    truncated = true;
                    continue;
                }

                var chunk = new string(buffer, 0, read);
                var available = MaximumStandardErrorBytes - retainedBytes;
                var acceptedCharacters = chunk.Length;
                while (acceptedCharacters > 0 &&
                    Encoding.UTF8.GetByteCount(chunk.Substring(0, acceptedCharacters)) > available)
                {
                    acceptedCharacters--;
                }
                if (acceptedCharacters != 0)
                {
                    var accepted = chunk.Substring(0, acceptedCharacters);
                    retained.Append(accepted);
                    retainedBytes += Encoding.UTF8.GetByteCount(accepted);
                }
                if (acceptedCharacters != chunk.Length)
                {
                    truncated = true;
                }
            }

            if (truncated)
            {
                const string marker = " [stderr truncated]";
                while (retained.Length > 0 &&
                    Encoding.UTF8.GetByteCount(retained.ToString() + marker) >
                        MaximumStandardErrorBytes)
                {
                    retained.Length--;
                }
                retained.Append(marker);
            }
            return retained.ToString();
        }
    }
}
