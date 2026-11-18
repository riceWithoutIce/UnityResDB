"""Real owned temporary files; synthetic crash/clock/gateway inputs, never Unity."""
from dataclasses import replace
import hashlib
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from fixture_store import FixtureStore, FixtureUnknown, OwnedSandbox, SimulatedCrash, _pack
from maintenance import Coordinator
from test_maintenance import BINDING, NEXT, LIMITS, coordinator, observation, proof


class FileReconciliationFaults(unittest.TestCase):
    def setUp(self):
        self.sandbox = OwnedSandbox()
        self.sandbox.__enter__()

    def tearDown(self):
        self.sandbox.__exit__(None, None, None)

    def create(self, name="case", model=None):
        return FixtureStore.create(self.sandbox, name, model or coordinator(),
                                   "service-owner-1", "fixture-clock-1", 100)

    def load(self, name="case", now=110, **kwargs):
        return FixtureStore.load(self.sandbox, name, kwargs.get("owner", "service-owner-1"),
                                 kwargs.get("clock", "fixture-clock-1"), now)

    @staticmethod
    def files(store):
        return {path.name: hashlib.sha256(path.read_bytes()).hexdigest()
                for path in store.root.iterdir()}

    @staticmethod
    def request_files(store):
        return {name: digest for name, digest in FileReconciliationFaults.files(store).items()
                if name.endswith(".request.json")}

    def submit_recovery(self, store, now=100):
        store.begin(observation(), now)
        return store.submit("recovery", observation(), now)

    def direct_complete(self, store, now=100):
        obs = observation("baseline_required")
        store.begin(obs, now)
        child = store.submit("full", obs, now)
        store.result(child, "succeeded", None, "generation-new", now)
        self.assertEqual(store.verify(proof(), now), "complete")
        return child

    def test_normal_gap_full_and_real_file_rebuild(self):
        store = self.create()
        child = self.submit_recovery(store)
        original_request = self.request_files(store)
        store = self.load(now=107)
        self.assertEqual(store.model.state, "recovery_running")
        self.assertEqual(store.model.charged_ms, 7)
        store.result(child, "succeeded", NEXT, "", 108)
        store = self.load(now=111)
        self.assertEqual(store.model.state, "waiting_full")
        full = store.submit("full", observation("baseline_required", NEXT), 112)
        store.result(full, "succeeded", None, "generation-new", 115)
        store = self.load(now=118)
        self.assertEqual(store.model.state, "verifying")
        self.assertEqual(store.verify(proof(NEXT), 120), "complete")
        self.assertEqual(store.model.charged_ms, 20)
        self.assertEqual(store.model.authority_elapsed_ms, 20)
        self.assertEqual(len(self.request_files(store)), 2)
        for name, digest in original_request.items():
            self.assertEqual(self.files(store)[name], digest)

    def test_parent_intent_and_partial_request_crashes_never_recreate(self):
        for number, stage in enumerate(("after_parent_snapshot", "after_intent_snapshot",
                                        "during_request_write", "after_snapshot_temp")):
            with self.subTest(stage=stage):
                name = f"fault-{number}"
                store = self.create(name)
                if stage != "after_parent_snapshot":
                    store.begin(observation(), 100)
                store.fault_at = stage
                with self.assertRaises(SimulatedCrash):
                    if stage == "after_parent_snapshot":
                        store.begin(observation(), 100)
                    else:
                        store.submit("recovery", observation(), 100)
                before = self.files(store)
                with self.assertRaises(FixtureUnknown):
                    self.load(name)
                self.assertEqual(self.files(store), before)
                with self.assertRaises(FixtureUnknown):
                    store.submit("recovery", observation(), 111)
                self.assertEqual(self.files(store), before)

    def test_request_without_ack_is_observed_not_reenqueued(self):
        store = self.create()
        store.begin(observation(), 100)
        store.fault_at = "after_request_create"
        with self.assertRaises(SimulatedCrash):
            store.submit("recovery", observation(), 100)
        request_before = self.request_files(store)
        child = store.model.children[0].id
        restored = self.load(now=110)
        self.assertEqual(restored.model.state, "recovery_submit_intent")
        self.assertEqual(restored.model.charged_ms, 10)
        self.assertEqual(restored.submit("recovery", observation(), 111), child)
        self.assertEqual(restored.model.state, "recovery_submit_intent")
        self.assertEqual(self.request_files(restored), request_before)
        restored.acknowledge(child, 112)
        self.assertEqual(restored.model.state, "recovery_running")
        self.assertEqual(self.request_files(restored), request_before)

    def test_ack_before_snapshot_reconciles_original_id_once(self):
        for number, stage in enumerate(("after_ack_create", "after_ack_snapshot")):
            with self.subTest(stage=stage):
                name = f"ack-{number}"
                store = self.create(name)
                store.begin(observation(), 100)
                store.fault_at = stage
                with self.assertRaises(SimulatedCrash):
                    store.submit("recovery", observation(), 100)
                requests = self.request_files(store)
                restored = self.load(name, now=110)
                self.assertEqual(restored.model.state, "recovery_running")
                for now in (110, 111, 112):
                    restored.submit("recovery", observation(), now)
                self.assertEqual(self.request_files(restored), requests)
                self.assertEqual(len(restored.model.children), 1)

    def test_result_before_snapshot_is_absorbed_once(self):
        for number, stage in enumerate(("after_result_create", "after_result_snapshot")):
            with self.subTest(stage=stage):
                name = f"result-{number}"
                store = self.create(name)
                child = self.submit_recovery(store)
                requests = self.request_files(store)
                store.fault_at = stage
                with self.assertRaises(SimulatedCrash):
                    store.result(child, "succeeded", NEXT, "", 105)
                restored = self.load(name, now=110)
                self.assertEqual(restored.model.state, "waiting_full")
                self.assertEqual(restored.model.binding, NEXT)
                restored.result(child, "succeeded", NEXT, "", 110)
                restored = self.load(name, now=110)
                self.assertEqual(restored.model.charged_ms, 10)
                self.assertEqual(len(restored.model.children), 1)
                self.assertEqual(self.request_files(restored), requests)

    def test_exclusive_matching_request_from_interrupted_gateway_is_adopted(self):
        store = self.create()
        store.begin(observation(), 100)
        store.fault_at = "after_intent_snapshot"
        with self.assertRaises(SimulatedCrash):
            store.submit("recovery", observation(), 100)
        child = store.model.children[0]
        path = store.root / store._filename(child.id, "request")
        path.write_bytes(_pack(store._request(store.model.attempt, child)))
        restored = self.load(now=105)
        self.assertEqual(restored.model.state, "recovery_submit_intent")
        original = path.read_bytes()
        restored.acknowledge(child.id, 106)
        self.assertEqual(path.read_bytes(), original)
        self.assertEqual(restored.model.state, "recovery_running")

    def test_missing_original_request_and_orphans_fail_without_writes(self):
        for number, drift in enumerate(("missing", "orphan", "ack-missing", "result-missing")):
            with self.subTest(drift=drift):
                name = f"missing-{number}"
                store = self.create(name)
                child = self.submit_recovery(store)
                if drift == "missing":
                    (store.root / store._filename(child, "request")).unlink()
                elif drift == "orphan":
                    (store.root / "child-orphan.request.json").write_bytes(_pack({"orphan": True}))
                elif drift == "ack-missing":
                    (store.root / store._filename(child, "ack")).unlink()
                else:
                    store.result(child, "succeeded", NEXT, "", 100)
                    (store.root / store._filename(child, "result")).unlink()
                before = self.files(store)
                with self.assertRaises(FixtureUnknown):
                    self.load(name)
                self.assertEqual(self.files(store), before)

    def test_request_ack_and_result_drift_and_hash_fail_without_writes(self):
        for number, drift in enumerate(("request", "ack", "result", "hash", "truncated")):
            with self.subTest(drift=drift):
                name = f"drift-{number}"
                store = self.create(name)
                child = self.submit_recovery(store)
                if drift == "result":
                    store.result(child, "succeeded", NEXT, "", 100)
                suffix = drift if drift in ("request", "ack", "result") else "request"
                path = store.root / store._filename(child, suffix)
                document = json.loads(path.read_bytes())
                if drift == "request":
                    document["payload"]["binding"]["scope"] = "other-scope"
                    path.write_bytes(_pack(document["payload"]))
                elif drift == "ack":
                    document["payload"]["request_hash"] = "wrong"
                    path.write_bytes(_pack(document["payload"]))
                elif drift == "result":
                    document["payload"]["new_binding"]["producer_epoch"] = "conflict"
                    path.write_bytes(_pack(document["payload"]))
                elif drift == "hash":
                    document["sha256"] = "wrong"
                    path.write_text(json.dumps(document), encoding="utf-8")
                else:
                    path.write_bytes(b'{"payload":')
                before = self.files(store)
                with self.assertRaises(FixtureUnknown):
                    self.load(name)
                self.assertEqual(self.files(store), before)

    def test_corrupt_or_missing_snapshot_and_read_error_are_unknown(self):
        for number, drift in enumerate(("missing", "corrupt", "read-error")):
            with self.subTest(drift=drift):
                name = f"snapshot-{number}"
                store = self.create(name)
                snapshot = store.root / "snapshot.json"
                if drift == "missing":
                    snapshot.unlink()
                elif drift == "corrupt":
                    snapshot.write_bytes(b"not-json")
                before = self.files(store)
                if drift == "read-error":
                    with patch.object(Path, "open", side_effect=PermissionError("fixture read denied")):
                        with self.assertRaises(FixtureUnknown):
                            self.load(name)
                else:
                    with self.assertRaises(FixtureUnknown):
                        self.load(name)
                self.assertEqual(self.files(store), before)

    def test_live_read_error_retires_store_no_retry(self):
        store = self.create()
        self.submit_recovery(store)
        before = self.files(store)
        with patch.object(Path, "open", side_effect=PermissionError("fixture read denied")):
            with self.assertRaises(FixtureUnknown):
                store.observe(105)
        self.assertTrue(store.blocked)
        with self.assertRaises(FixtureUnknown):
            store.observe(106)
        self.assertEqual(self.files(store), before)

    def test_conflicting_duplicate_result_is_unknown_not_overwritten(self):
        store = self.create()
        child = self.submit_recovery(store)
        store.result(child, "succeeded", NEXT, "", 100)
        before = self.files(store)
        with self.assertRaises(FixtureUnknown):
            store.result(child, "failed", None, "", 105)
        self.assertEqual(self.files(store), before)
        self.assertTrue(store.blocked)

    def test_rebuilt_object_retires_old_handle_before_stale_write(self):
        old = self.create()
        self.submit_recovery(old)
        restored = self.load(now=120)
        before = self.files(restored)
        with self.assertRaises(FixtureUnknown):
            old.set_enabled(False, 121)
        self.assertEqual(self.files(restored), before)
        self.assertEqual(restored.model.charged_ms, 20)

    def test_external_snapshot_change_detected_before_old_writer_overwrite(self):
        store = self.create()
        path = store.root / "snapshot.json"
        document = json.loads(path.read_bytes())["payload"]
        document["revision"] += 1
        path.write_bytes(_pack(document))
        before = self.files(store)
        with self.assertRaises(FixtureUnknown):
            store.set_enabled(False, 105)
        self.assertEqual(self.files(store), before)

    def test_clock_identity_backward_missing_or_invalid_cannot_refund(self):
        for number, clock in enumerate((("other-clock", 110), ("fixture-clock-1", 99),
                                       ("fixture-clock-1", None), ("fixture-clock-1", True))):
            with self.subTest(clock=clock):
                name = f"clock-{number}"
                store = self.create(name)
                self.submit_recovery(store)
                before = self.files(store)
                with self.assertRaises(FixtureUnknown):
                    self.load(name, now=clock[1], clock=clock[0])
                self.assertEqual(self.files(store), before)
        store = self.create("clock-missing")
        document = json.loads((store.root / "snapshot.json").read_bytes())["payload"]
        del document["clock"]["ms"]
        (store.root / "snapshot.json").write_bytes(_pack(document))
        before = self.files(store)
        with self.assertRaises(FixtureUnknown):
            self.load("clock-missing")
        self.assertEqual(self.files(store), before)

    def test_downtime_consumes_budget_and_late_result_does_not_restart(self):
        model = coordinator(limits=replace(LIMITS, attempt_ms=15))
        store = self.create(model=model)
        child = self.submit_recovery(store)
        restored = self.load(now=120)
        self.assertEqual(restored.model.reason, "attempt_budget_exhausted")
        self.assertEqual(restored.model.charged_ms, 20)
        restored.result(child, "succeeded", NEXT, "", 121)
        self.assertEqual(restored.model.status, "stopped")
        self.assertEqual(restored.model.binding, BINDING)
        self.assertIsNone(restored.submit("full", observation("baseline_required", NEXT), 122))
        self.assertEqual(len(self.request_files(restored)), 1)

    def test_owner_change_and_live_owner_marker_drift_stop(self):
        store = self.create()
        self.submit_recovery(store)
        before = self.files(store)
        with self.assertRaises(FixtureUnknown):
            self.load(owner="other-owner")
        self.assertEqual(self.files(store), before)
        store = self.load(now=110)
        marker = store.root / "owner.json"
        document = json.loads(marker.read_bytes())["payload"]
        document["owner"] = "other-owner"
        marker.write_bytes(_pack(document))
        before = self.files(store)
        with self.assertRaises(FixtureUnknown):
            store.set_enabled(False, 111)
        self.assertEqual(self.files(store), before)

    def test_disabled_and_stopped_work_remains_observable_without_new_children(self):
        store = self.create()
        child = self.submit_recovery(store)
        store.set_enabled(False, 101)
        store = self.load(now=105)
        store.result(child, "succeeded", NEXT, "", 106)
        self.assertEqual(store.model.state, "waiting_full")
        self.assertIsNone(store.submit("full", observation("baseline_required", NEXT), 107))
        self.assertEqual(len(self.request_files(store)), 1)
        store.stop(108)
        store.result(child, "succeeded", NEXT, "", 109)
        self.assertEqual(store.model.reason, "fixture_user_stop")
        self.assertEqual(len(self.request_files(store)), 1)

    def test_stop_preserves_late_full_publication_and_never_calls_fresh(self):
        store = self.create()
        obs = observation("baseline_required")
        store.begin(obs, 100)
        child = store.submit("full", obs, 100)
        store.stop(101)
        store.result(child, "succeeded", None, "late-generation", 102)
        store = self.load(now=103)
        self.assertEqual(store.model.status, "stopped")
        self.assertEqual(store.model.attempt.generation, "late-generation")
        self.assertEqual(store.verify(proof(), 104), "stopped")
        self.assertEqual(len(self.request_files(store)), 1)

    def test_queries_are_byte_for_byte_read_only(self):
        store = self.create()
        before = self.files(store)
        self.assertEqual(store.query(True, replace(observation(), generation="old")), "freshness_required")
        self.assertEqual(store.query(False, replace(observation(), generation="old")), "stored")
        self.assertEqual(store.model.episodes, 0)
        self.assertEqual(self.files(store), before)

    def test_direct_baseline_armed_first_gap_same_continuity_is_legal(self):
        store = self.create()
        self.direct_complete(store)
        self.assertTrue(store.arm_checkpoint("checkpoint-1", proof(), 101))
        store = self.load(now=105)
        gap = replace(observation(), gap_evidence="first-gap-after-checkpoint")
        self.assertEqual(store.begin(gap, 106), "waiting_recovery")
        self.assertEqual(store.model.episodes, 2)
        self.assertTrue(store.model.armed_checkpoint["consumed"])
        self.assertFalse(store.arm_checkpoint("checkpoint-1", proof(), 106))
        child = store.submit("recovery", gap, 107)
        store.result(child, "succeeded", NEXT, "", 108)
        full = store.submit("full", observation("baseline_required", NEXT), 109)
        store.result(full, "succeeded", None, "generation-new", 110)
        self.assertEqual(store.verify(proof(NEXT), 111), "complete")
        self.assertFalse(store.arm_checkpoint("checkpoint-1", proof(NEXT), 111))
        store.begin(gap, 112)  # An old first gap can never create a third episode.
        self.assertEqual(store.model.episodes, 2)
        self.assertEqual(len(self.request_files(store)), 3)

    def test_arm_requires_current_success_proof_and_does_not_revive_failure(self):
        store = self.create()
        self.assertFalse(store.arm_checkpoint("checkpoint", proof(), 100))
        self.direct_complete(store)
        for wrong in (replace(proof(), freshness="baseline_required"),
                      replace(proof(), applied_generation="old"),
                      replace(proof(), binding=NEXT)):
            self.assertFalse(store.arm_checkpoint("checkpoint", wrong, 100))
        self.assertTrue(store.arm_checkpoint("checkpoint", proof(), 100))
        self.assertTrue(store.arm_checkpoint("checkpoint", proof(), 100))  # Idempotent, not a new arm.
        store.stop(101)
        self.assertFalse(store.arm_checkpoint("checkpoint", proof(), 102))
        self.assertEqual(store.model.status, "stopped")

    def test_same_continuity_without_arm_still_stops_old_model_oracle(self):
        store = self.create()
        self.direct_complete(store)
        self.assertEqual(store.begin(observation(), 101), "stopped")
        self.assertEqual(store.model.reason, "not_a_new_episode")
        self.assertEqual(store.model.episodes, 1)

    def test_gap_during_armed_attempt_still_stops(self):
        store = self.create()
        self.direct_complete(store)
        store.arm_checkpoint("checkpoint", proof(), 100)
        gap = replace(observation(), gap_evidence="gap-new")
        store.begin(gap, 100)
        child = store.submit("recovery", gap, 100)
        store.result(child, "succeeded", NEXT, "", 100)
        full = store.submit("full", observation("baseline_required", NEXT), 100)
        store.result(full, "succeeded", None, "generation-new", 100)
        store.verify(replace(observation(binding=NEXT), gap_evidence="gap-again"), 101)
        self.assertEqual(store.model.reason, "gap_during_attempt")
        self.assertEqual(store.model.attempt.generation, "generation-new")

    def test_illegal_roots_and_existing_root_leave_external_sentinel_unchanged(self):
        with tempfile.TemporaryDirectory(prefix="resdb-fixture-external-") as external_name:
            external = Path(external_name)
            sentinel = external / "sentinel.txt"
            sentinel.write_bytes(b"outside-fixture-do-not-touch")
            before = sentinel.read_bytes()
            for name in (str(external), "../outside", "nested/root", "nested\\root", "", ".", ".."):
                with self.subTest(name=name):
                    with self.assertRaises(FixtureUnknown):
                        self.create(name)
                    self.assertEqual(sentinel.read_bytes(), before)
            with self.assertRaises(FixtureUnknown):
                FixtureStore.create(external, "fixture", coordinator(), "service-owner-1", "clock", 0)
            store = self.create()
            own_before = self.files(store)
            with self.assertRaises(FixtureUnknown):
                self.create()  # A supplied existing root is never adopted by create.
            self.assertEqual(self.files(store), own_before)
            self.assertEqual(sentinel.read_bytes(), before)

    def test_reparse_ancestor_guard_and_real_symlink_if_available(self):
        store = self.create()
        before = self.files(store)
        real_lstat = os.lstat

        class ReparseInfo:
            st_mode = 0
            st_file_attributes = 0x400

        def fixture_reparse(path, *args, **kwargs):
            return ReparseInfo() if Path(path) == store.root else real_lstat(path, *args, **kwargs)

        with patch("fixture_store.os.lstat", side_effect=fixture_reparse):
            with self.assertRaises(FixtureUnknown):
                self.load()
        self.assertEqual(self.files(store), before)
        with tempfile.TemporaryDirectory(prefix="resdb-fixture-symlink-target-") as external_name:
            external = Path(external_name)
            sentinel = external / "sentinel.txt"
            sentinel.write_bytes(b"external")
            link = self.sandbox.path / "linked"
            try:
                link.symlink_to(external, target_is_directory=True)
            except OSError:
                return  # Windows may forbid symlink creation; reparse branch above always executes.
            with self.assertRaises(FixtureUnknown):
                self.load("linked")
            self.assertEqual(sentinel.read_bytes(), b"external")
            link.unlink()

    def test_default_model_restore_still_unknown_after_file_adapter_addition(self):
        model = coordinator()
        model.begin(observation())
        self.assertEqual(Coordinator.from_json(model.to_json()).status, "unknown")

    def test_repeated_submit_changed_binding_stops_before_old_result_can_advance(self):
        for number, field in enumerate(("config", "scope", "profile", "editor_session", "instance")):
            with self.subTest(field=field):
                store = self.create(f"repeat-binding-{number}")
                child = self.submit_recovery(store)
                requests = self.request_files(store)
                changed = replace(observation(), binding=replace(BINDING, **{field: "changed"}))
                self.assertEqual(store.submit("recovery", changed, 101), child)
                self.assertEqual(store.model.reason, "binding_changed")
                self.assertEqual(store.model.status, "stopped")
                store.result(child, "succeeded", NEXT, "", 102)
                self.assertEqual(store.model.binding, BINDING)
                self.assertIsNone(store.submit("full", observation("baseline_required", NEXT), 103))
                self.assertEqual(store.verify(proof(NEXT), 104), "stopped")
                self.assertEqual(self.request_files(store), requests)

    def test_repeated_submit_gap_and_disabled_binding_observations_still_stop(self):
        store = self.create()
        child = self.submit_recovery(store)
        store.set_enabled(False, 101)
        changed = replace(observation(), binding=replace(BINDING, config="changed"))
        store.submit("recovery", changed, 102)
        self.assertEqual(store.model.reason, "binding_changed")
        store.result(child, "succeeded", NEXT, "", 103)
        self.assertEqual(store.model.status, "stopped")
        store = self.create("gap-repeat")
        obs = observation("baseline_required")
        store.begin(obs, 100)
        full = store.submit("full", obs, 100)
        store.result(full, "succeeded", None, "generation-new", 100)
        requests = self.request_files(store)
        # Repeated Full submission observes a newly reported gap, not just its old ID.
        store.submit("full", observation(), 101)
        self.assertEqual(store.model.reason, "gap_during_attempt")
        self.assertEqual(self.request_files(store), requests)

    def test_new_child_reconciles_missing_or_drifted_predecessor_before_any_write(self):
        for number, damage in enumerate(("request-missing", "ack-missing", "result-missing",
                                        "request-drift", "ack-drift", "result-drift")):
            with self.subTest(damage=damage):
                store = self.create(f"predecessor-{number}")
                child = self.submit_recovery(store)
                store.result(child, "succeeded", NEXT, "", 101)
                suffix, operation = damage.split("-")
                path = store.root / store._filename(child, suffix)
                if operation == "missing":
                    path.unlink()
                else:
                    document = json.loads(path.read_bytes())["payload"]
                    document["owner"] = "drifted-owner"
                    path.write_bytes(_pack(document))
                before = self.files(store)
                with self.assertRaises(FixtureUnknown):
                    store.submit("full", observation("baseline_required", NEXT), 102)
                self.assertEqual(self.files(store), before)
                self.assertEqual(len(store.model.children), 1)
                self.assertEqual(len(self.request_files(store)), 0 if damage == "request-missing" else 1)
                self.assertTrue(store.blocked)
                with self.assertRaises(FixtureUnknown):
                    store.submit("full", observation("baseline_required", NEXT), 103)
                self.assertEqual(self.files(store), before)

    def test_repeated_recovery_with_changed_first_gap_stops_original_attempt(self):
        store = self.create()
        child = self.submit_recovery(store)
        requests = self.request_files(store)
        changed = replace(observation(), gap_evidence="other-first-gap")
        self.assertEqual(store.submit("recovery", changed, 101), child)
        self.assertEqual(store.model.reason, "conflicting_first_gap_evidence")
        self.assertEqual(self.request_files(store), requests)
        store.result(child, "succeeded", NEXT, "", 102)
        self.assertEqual(store.model.status, "stopped")
        self.assertEqual(store.model.binding, BINDING)

    def test_full_running_submit_either_kind_with_new_gap_stops_without_new_child(self):
        for kind in ("recovery", "full"):
            with self.subTest(kind=kind):
                store = self.create(f"full-gap-{kind}")
                recovery = self.submit_recovery(store)
                store.result(recovery, "succeeded", NEXT, "", 101)
                full = store.submit("full", observation("baseline_required", NEXT), 102)
                requests = self.request_files(store)
                store.submit(kind, replace(observation(binding=NEXT), gap_evidence="new-gap"), 103)
                self.assertEqual(store.model.reason, "gap_during_attempt")
                self.assertEqual(self.request_files(store), requests)
                store.result(full, "succeeded", None, "late-generation", 104)
                self.assertEqual(store.model.attempt.generation, "late-generation")
                self.assertEqual(store.model.status, "stopped")


if __name__ == "__main__":
    unittest.main(verbosity=2)
