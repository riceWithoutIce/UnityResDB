#nullable disable

using System;
using System.Globalization;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Read-only presentation of existing observations. Never admits or repairs work.
    internal static class UnityResDBProjectPresentation
    {
        internal static string Service(string supervisorState, string error, bool configured)
        {
            if (!configured) return "Not ready: initialize a valid project binding";
            if (!string.IsNullOrEmpty(error)) return "Readiness failed / unavailable: " + supervisorState;
            if (supervisorState == "Service ready" ||
                supervisorState == "Service ready; first full index required")
                return "Service ready (query transport confirmed)";
            if (supervisorState == "Starting" || supervisorState == "Confirming query transport")
                return "Starting: " + supervisorState;
            return "Readiness not confirmed (" + (supervisorState ?? "observation unavailable") + ")";
        }

        internal static string Index(
            UnityResDBExternalServiceStatus status, string error, string supervisorState)
        {
            if (!string.IsNullOrEmpty(error)) return "Availability not confirmed: status read failed";
            if (status != null && !string.IsNullOrEmpty(status.ActiveGeneration))
                return "Available generation (last observed): " + status.ActiveGeneration;
            if (status != null || supervisorState == "Service ready; first full index required")
                return "尚无可查询索引，请先完成首次索引";
            return "Index availability not confirmed; refresh / diagnose Service";
        }

        internal static string Operation(UnityResDBExternalServiceStatus status,
            UnityResDBExternalCommand request, UnityResDBExternalCommand claim,
            bool cancelPending, bool observationError)
        {
            var pending = claim ?? request;
            if (pending != null && (status == null || status.CommandId != pending.CommandId))
                return (cancelPending ? "取消请求已提交；" : string.Empty) +
                    (claim != null ? "Claimed; phase / outcome not confirmed" : "Index request queued; not yet admitted");
            if (status != null && status.CommandPublication == "published" &&
                (status.CommandCompletion != "completed" || claim != null))
                return "索引已生效，任务待恢复 / terminal convergence pending";
            if (status != null && status.WorkerPhase == "cancelled")
                return "Cancelled / 已取消; preserve any prior available generation";
            if (status != null && (status.WorkerPhase == "failed" || status.ServiceState == "failed"))
                return "Failed / 失败; see the retained phase and reason on Index";
            if (cancelPending) return "取消请求已提交；等待终态确认 / cancelling";
            if (request != null) return "Index request queued; not yet admitted";
            if (status != null && (status.ServiceState == "running" || status.ServiceState == "draining"))
                return "Observed " + status.ServiceState + ": " + status.WorkerPhase;
            if (claim != null) return "Unfinished index claim; terminal convergence not confirmed";
            if (observationError)
                return status != null && status.CommandPublication == "published"
                    ? "索引已生效，终态收敛未确认 / control observations unavailable"
                    : "Operation observation unavailable";
            if (status != null && status.CommandPublication == "published" &&
                status.CommandCompletion == "completed" &&
                !string.IsNullOrEmpty(status.CommandGeneration) &&
                status.CommandGeneration == status.ActiveGeneration)
                return status.Command == "full_rebuild_v2" || status.Command == "fast_full_rebuild_v1" ||
                    status.Command == "full_rebuild_v1"
                    ? "Full Rebuild 完成 (publication and terminal convergence observed)"
                    : "Index command completed (publication and terminal convergence observed)";
            if (status == null) return "Operation observation unavailable";
            if (status.WorkerPhase == "complete") return "Terminal phase observed; publication / convergence not confirmed";
            return !status.FirstFullComplete ? "尚未开始首次索引 / Idle" : "Idle";
        }

        internal static string Progress(UnityResDBExternalServiceStatus status)
        {
            var processed = status.ProcessedRecords.ToString(CultureInfo.InvariantCulture);
            var phase = status.WorkerPhase;
            if (status.TotalRecords > 0)
                return phase + ": " + processed + " / " +
                    status.TotalRecords.ToString(CultureInfo.InvariantCulture) +
                    " records (phase only; not whole-job completion)";
            return phase + ": " + processed + " records observed; total / percentage unavailable";
        }

        internal static string CancelReason(bool configured, bool running, bool hasRequest,
            bool hasClaim, bool publishedRecovery, bool cancelPending)
        {
            if (!configured) return "Cancel requires a valid initialized formal binding.";
            if (publishedRecovery) return "Index is published; use Complete Published Command instead of Cancel.";
            if (cancelPending) return "取消请求已提交；等待终态确认。";
            if (!running && !hasRequest && !hasClaim) return "No running operation or unfinished index request / claim to cancel.";
            return null;
        }
    }
}
