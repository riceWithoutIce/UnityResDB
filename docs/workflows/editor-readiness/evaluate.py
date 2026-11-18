"""Classify a normalized read-only Editor probe; never authorizes mutations.

No network, process, Unity or filesystem mutation. The caller must preserve and
validate original tool envelopes before constructing this documented packet.
"""
import argparse
import json
import math
import ntpath
import time
from pathlib import Path


def _path(value):
    if not isinstance(value, str) or not value or not ntpath.isabs(value):
        raise ValueError("absolute_path_required")
    return ntpath.normcase(ntpath.normpath(value))


def _number(value):
    return type(value) in (int, float) and math.isfinite(value)


def evaluate(packet, now_ms):
    result = dict(readOnlyAdmission=False, mutationAdmission=False,
                  status="STOP_EDITOR_READ_ONLY_GATE", reasons=[],
                  remainingMutationChecks=["current_test_run_state",
                                           "domain_reload_pending_state"],
                  resdbFreshness="not_evaluated")
    try:
        if packet["schema"] != "unity-editor-readonly-admission/v1":
            raise ValueError("unsupported_packet_schema")
        target, bound = packet["target"], packet["binding"]
        state, probe, invocation = packet["state"], packet["probe"], packet["invocation"]
        if (not isinstance(target["instanceId"], str)
                or "@" not in target["instanceId"]
                or bound["instanceId"] != target["instanceId"]
                or state["unity"]["instance_id"] != target["instanceId"]):
            raise ValueError("instance_mismatch")
        version = target["unityVersion"]
        if not isinstance(version, str) or not version or any(v != version for v in (
                bound["unityVersion"], state["unity"]["unity_version"], probe["unityVersion"])):
            raise ValueError("version_mismatch")
        root = _path(target["projectRoot"])
        if _path(bound["projectRoot"]) != root or _path(probe["dataPath"]) != ntpath.join(root, "assets"):
            raise ValueError("project_mismatch")
        if type(target["processId"]) is not int or target["processId"] <= 0 or (
                type(probe["processId"]) is not int or probe["processId"] != target["processId"]):
            raise ValueError("process_mismatch")
        if not isinstance(invocation["nonce"], str) or len(invocation["nonce"]) < 16 or (
                probe["nonce"] != invocation["nonce"]):
            raise ValueError("nonce_mismatch")
        if invocation["success"] is not True:
            raise ValueError("probe_failed")
        issued, completed, sample = (invocation["issuedUnixMs"], invocation["completedUnixMs"],
                                     probe["sampleUnixMs"])
        elapsed = invocation["elapsedMs"]
        if not all(_number(n) for n in (issued, completed, sample, elapsed, now_ms)):
            raise ValueError("invalid_timing")
        if (not 0 <= elapsed <= 5000 or not 0 <= completed - issued <= 5000
                or not issued <= sample <= completed or not 0 <= now_ms - completed <= 10000):
            raise ValueError("probe_outside_time_budget")
        if not _number(probe["editorTimeSeconds"]) or probe["editorTimeSeconds"] < 0:
            raise ValueError("invalid_editor_time")
        for key in ("isCompiling", "isUpdating", "isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"):
            if probe[key] is not False:
                raise ValueError("live_busy_or_unknown:" + key)
        # Focus is evidence, never a readiness requirement.
        if type(probe["isApplicationActive"]) is not bool:
            raise ValueError("invalid_focus_observation")
        if state["schema_version"] != "unity-mcp/editor_state@2":
            raise ValueError("unsupported_state_schema")
        if state["activity"]["phase"] != "idle" or state["unity"]["is_batch_mode"] is not False:
            raise ValueError("cached_activity_not_idle")
        cached_flags = (
            state["compilation"]["is_compiling"], state["compilation"]["is_domain_reload_pending"],
            state["assets"]["is_updating"], state["assets"]["external_changes_dirty"],
            state["assets"]["refresh"]["is_refresh_in_progress"], state["tests"]["is_running"],
            state["editor"]["play_mode"]["is_playing"], state["editor"]["play_mode"]["is_paused"],
            state["editor"]["play_mode"]["is_changing"],
        )
        if any(flag is not False for flag in cached_flags):
            raise ValueError("cached_busy_or_unknown")
        reasons = state["advice"]["blocking_reasons"]
        if reasons == ["stale_status"]:
            if state["advice"]["ready_for_tools"] is not False or state["staleness"]["is_stale"] is not True:
                raise ValueError("inconsistent_stale_advice")
            basis = "stale_only_with_current_public_probe"
        elif reasons == []:
            if state["advice"]["ready_for_tools"] is not True or state["staleness"]["is_stale"] is not False:
                raise ValueError("inconsistent_ready_advice")
            basis = "snapshot_and_current_public_probe"
        else:
            raise ValueError("additional_or_unknown_blocker")
        result.update(readOnlyAdmission=True, status="PASS_EDITOR_READ_ONLY_GATE", basis=basis)
    except (KeyError, TypeError, ValueError, AttributeError, OverflowError) as error:
        result["reasons"] = [str(error)]
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("packet", type=Path)
    args = parser.parse_args()
    try:
        packet = json.loads(args.packet.read_text(encoding="utf-8-sig"))
        verdict = evaluate(packet, time.time_ns() // 1_000_000)
    except (OSError, UnicodeError, ValueError) as error:
        parser.exit(2, "Invalid input: " + str(error) + "\n")
    print(json.dumps(verdict, indent=2, ensure_ascii=False))
    raise SystemExit(0 if verdict["readOnlyAdmission"] else 1)
