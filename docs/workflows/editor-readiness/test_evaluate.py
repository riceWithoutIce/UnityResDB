import copy
import unittest

from evaluate import evaluate
from finalize_probe import unwrap_execute


def packet():
    return {
        "schema": "unity-editor-readonly-admission/v1",
        "target": {"instanceId": "Client@abc123", "projectRoot": "F:/work/ZT/Client",
                   "unityVersion": "2022.3.47f1", "processId": 5528},
        "binding": {"instanceId": "Client@abc123", "projectRoot": "f:\\work\\ZT\\Client",
                    "unityVersion": "2022.3.47f1"},
        "state": {
            "schema_version": "unity-mcp/editor_state@2",
            "unity": {"instance_id": "Client@abc123", "unity_version": "2022.3.47f1", "is_batch_mode": False},
            "activity": {"phase": "idle"},
            "compilation": {"is_compiling": False, "is_domain_reload_pending": False},
            "assets": {"is_updating": False, "external_changes_dirty": False,
                       "refresh": {"is_refresh_in_progress": False}},
            "tests": {"is_running": False},
            "editor": {"play_mode": {"is_playing": False, "is_paused": False, "is_changing": False}},
            "advice": {"ready_for_tools": False, "blocking_reasons": ["stale_status"]},
            "staleness": {"is_stale": True},
        },
        "probe": {"nonce": "test-attempt-unique-123", "processId": 5528,
                  "sampleUnixMs": 100100, "editorTimeSeconds": 70.5,
                  "dataPath": "F:/work/ZT/Client/Assets", "unityVersion": "2022.3.47f1",
                  "isCompiling": False, "isUpdating": False, "isPlaying": False,
                  "isPaused": False, "isPlayingOrWillChangePlaymode": False,
                  "isApplicationActive": False},
        "invocation": {"nonce": "test-attempt-unique-123", "success": True,
                       "issuedUnixMs": 100000, "completedUnixMs": 100200, "elapsedMs": 200},
    }


class ReadOnlyGateTests(unittest.TestCase):
    def verdict(self, p):
        verdict = evaluate(p, 100300)
        # No input, including a fresh/healthy snapshot, can authorize a mutation.
        self.assertIs(verdict["mutationAdmission"], False)
        self.assertEqual(verdict["resdbFreshness"], "not_evaluated")
        return verdict["readOnlyAdmission"]

    def test_background_stale_can_read_without_focus_change(self):
        p = packet()
        before = copy.deepcopy(p)
        self.assertTrue(self.verdict(p))
        self.assertEqual(p, before)
        p["probe"]["isApplicationActive"] = True
        self.assertTrue(self.verdict(p))

    def test_fresh_snapshot_still_never_authorizes_mutation(self):
        p = packet()
        p["state"]["advice"] = {"ready_for_tools": True, "blocking_reasons": []}
        p["state"]["staleness"]["is_stale"] = False
        self.assertTrue(self.verdict(p))

    def test_live_busy_and_unknown_stop(self):
        for flag in ("isCompiling", "isUpdating", "isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"):
            for value in (True, None, 0, "false"):
                with self.subTest(flag=flag, value=value):
                    p = packet()
                    p["probe"][flag] = value
                    self.assertFalse(self.verdict(p))

    def test_additional_blocker_cannot_be_dropped(self):
        for blocker in ("compiling", "domain_reload", "running_tests", "asset_refresh", "new_unknown"):
            p = packet()
            p["state"]["advice"]["blocking_reasons"].append(blocker)
            self.assertFalse(self.verdict(p))

    def test_cached_safety_unknown_or_busy_stops(self):
        for group, flag in (("tests", "is_running"), ("compilation", "is_domain_reload_pending")):
            for value in (None, True):
                p = packet()
                p["state"][group][flag] = value
                self.assertFalse(self.verdict(p))

    def test_wrong_project_version_pid_instance_and_nonce_stop(self):
        variants = []
        for section, key, value in (
                ("probe", "dataPath", "F:/work/Other/Assets"),
                ("probe", "unityVersion", "2022.3.62f3"),
                ("probe", "processId", 48544),
                ("probe", "nonce", "old-attempt-nonce"),
                ("binding", "instanceId", "Other@abc123")):
            p = packet()
            p[section][key] = value
            variants.append(p)
        for p in variants:
            self.assertFalse(self.verdict(p))

    def test_expired_slow_future_or_replayed_probe_stops(self):
        for section, key, value in (
                ("invocation", "completedUnixMs", 80000),
                ("invocation", "elapsedMs", 5001),
                ("invocation", "completedUnixMs", 100400),
                ("probe", "sampleUnixMs", 99999),
                ("probe", "sampleUnixMs", 100201),
                ("probe", "sampleUnixMs", float("nan"))):
            p = packet()
            p[section][key] = value
            self.assertFalse(self.verdict(p))

    def test_inconsistent_advice_missing_fields_and_bad_envelopes_stop(self):
        p = packet()
        p["state"]["advice"]["ready_for_tools"] = True
        self.assertFalse(self.verdict(p))
        p = packet()
        del p["probe"]["isUpdating"]
        self.assertFalse(self.verdict(p))
        p = packet()
        p["invocation"]["success"] = False
        self.assertFalse(self.verdict(p))
        for value in ({}, None, [], "unexpected"):
            self.assertFalse(self.verdict(value))

    def test_execution_envelope_requires_successful_result(self):
        import json
        response = {"success": True, "error": None, "data": {"result": {"nonce": "unique"}}}
        self.assertEqual(unwrap_execute({"structuredContent": response}), {"nonce": "unique"})
        self.assertEqual(unwrap_execute(json.dumps({"content": [{"type": "text", "text": json.dumps(response)}]})),
                         {"nonce": "unique"})
        for bad in ({"isError": True, "structuredContent": response},
                    {"structuredContent": {"success": False, "data": response["data"]}},
                    {"structuredContent": {"success": True, "error": "failed", "data": response["data"]}},
                    {"content": []}, {"structuredContent": {"success": True, "data": {"result": None}}}):
            with self.assertRaises(ValueError):
                unwrap_execute(bad)


if __name__ == "__main__":
    unittest.main()
