"""Fault traces for the isolated model; fixture numbers are not product defaults."""
from dataclasses import asdict, replace
import json
import unittest

from maintenance import Binding, Coordinator, Gate, Limits, Observation


BINDING = Binding("fixture-project", "Client@fixture", "editor-1", "config-1", "Goods",
                  "formal_base/v1", "producer-1", "queue-1", "revision-1")
NEXT = replace(BINDING, producer_epoch="producer-2", queue_epoch="queue-2",
               continuity_revision="revision-2")
SAFE = Gate(*([True] * 10))
LIMITS = Limits(wait_ms=100, attempt_ms=500, total_ms=900, max_episodes=2,
                authority_ms=2000, stable_ms=20)


def observation(freshness="gap", binding=BINDING, **kwargs):
    return Observation(binding, freshness, SAFE, ready_ms=20,
                       gap_evidence="gap-1" if freshness == "gap" else "", **kwargs)


def coordinator(**kwargs):
    return Coordinator.create(BINDING, "service-owner-1", kwargs.pop("limits", LIMITS),
                              enabled=kwargs.pop("enabled", True))


def full_to_verifying(model, binding=BINDING):
    obs = observation("baseline_required", binding)
    if model.status != "active":
        model.begin(obs)
    child = model.plan_child("full", obs)
    model.submitted(child.id)
    model.finish(child.id, generation="generation-new")
    return child


def gap_to_waiting_full(model):
    obs = observation()
    model.begin(obs)
    child = model.plan_child("recovery", obs)
    model.submitted(child.id)
    model.finish(child.id, new_binding=NEXT)
    return child


def proof(binding=BINDING, **kwargs):
    return observation("fresh", binding, generation="generation-new",
                       applied_generation="generation-new", **kwargs)


class MaintenanceFaultTraces(unittest.TestCase):
    def test_gap_recovery_full_and_fresh_are_separate(self):
        model = coordinator()
        gap_to_waiting_full(model)
        self.assertEqual(model.state, "waiting_full")
        full_to_verifying(model, NEXT)
        self.assertEqual(model.state, "verifying")
        self.assertEqual(model.verify(proof(NEXT)), "complete")
        self.assertEqual([c.kind for c in model.children], ["recovery", "full"])

    def test_baseline_direct_full_and_fresh_no_work(self):
        model = coordinator()
        self.assertEqual(model.begin(proof()), "no_work")
        self.assertEqual(model.episodes, 0)
        full_to_verifying(model)
        model.verify(proof())
        self.assertEqual([c.kind for c in model.children], ["full"])

    def test_default_disabled_and_pause_defer(self):
        model = Coordinator.create(BINDING, "owner", LIMITS)
        self.assertEqual(model.begin(observation()), "deferred")
        model.set_enabled(True)
        model.set_paused(True)
        self.assertEqual(model.begin(observation()), "deferred")
        self.assertEqual(model.episodes, 0)

    def test_each_busy_or_unknown_gate_prevents_dispatch(self):
        for name in asdict(SAFE):
            for unsafe in (False, None):
                with self.subTest(name=name, unsafe=unsafe):
                    model = coordinator()
                    obs = replace(observation(), gates=replace(SAFE, **{name: unsafe}))
                    model.begin(obs)
                    self.assertIsNone(model.plan_child("recovery", obs))
                    self.assertEqual(model.children, [])
                    model.elapse(LIMITS.wait_ms)
                    self.assertEqual(model.reason, "wait_budget_exhausted")

    def test_stable_window_prevents_early_dispatch(self):
        model = coordinator()
        obs = replace(observation(), ready_ms=19)
        model.begin(obs)
        self.assertIsNone(model.plan_child("recovery", obs))
        self.assertIsNotNone(model.plan_child("recovery", observation()))

    def test_repeated_gap_notifications_coalesce(self):
        model = coordinator()
        for _ in range(10):
            model.begin(observation())
        child = model.plan_child("recovery", observation())
        for _ in range(10):
            self.assertIsNone(model.plan_child("recovery", observation()))
        self.assertEqual(model.episodes, 1)
        self.assertEqual(len(model.children), 1)
        model.submitted(child.id)
        model.submitted(child.id)
        self.assertEqual(child.status, "submitted")

    def test_disable_observes_child_but_never_cancels_or_starts_next(self):
        model = coordinator()
        obs = observation()
        model.begin(obs)
        child = model.plan_child("recovery", obs)
        model.submitted(child.id)
        model.set_enabled(False)
        self.assertEqual(child.status, "submitted")
        model.finish(child.id, new_binding=NEXT)
        self.assertEqual(child.outcome, "succeeded")
        self.assertEqual(model.state, "waiting_full")
        self.assertIsNone(model.plan_child("full", observation("baseline_required", NEXT)))
        self.assertEqual(len(model.children), 1)

    def test_pause_prevents_next_child_and_budget_keeps_running(self):
        model = coordinator()
        gap_to_waiting_full(model)
        model.set_paused(True)
        model.elapse(10)
        self.assertIsNone(model.plan_child("full", observation("baseline_required", NEXT)))
        self.assertEqual(model.charged_ms, 10)
        model.set_paused(False)
        self.assertIsNotNone(model.plan_child("full", observation("baseline_required", NEXT)))

    def test_crash_matrix_never_reissues_unresolved_work(self):
        for stage in ("parent", "recovery_intent", "recovery_submitted", "recovery_finished",
                      "full_intent", "full_submitted", "full_finished"):
            with self.subTest(stage=stage):
                model = coordinator()
                obs = observation()
                model.begin(obs)
                if stage != "parent":
                    recovery = model.plan_child("recovery", obs)
                    if stage != "recovery_intent":
                        model.submitted(recovery.id)
                        if stage != "recovery_submitted":
                            model.finish(recovery.id, new_binding=NEXT)
                            if stage != "recovery_finished":
                                full = model.plan_child("full", observation("baseline_required", NEXT))
                                if stage != "full_intent":
                                    model.submitted(full.id)
                                    if stage != "full_submitted":
                                        model.finish(full.id, generation="generation-new")
                model.elapse(7)
                restored = Coordinator.from_json(model.to_json())
                self.assertEqual(restored.status, "unknown")
                before = len(restored.children)
                for _ in range(3):
                    restored.begin(observation())
                    restored.plan_child("recovery", observation())
                    restored.plan_child("full", observation("baseline_required", NEXT))
                    restored.elapse(1)
                self.assertEqual(len(restored.children), before)
                self.assertEqual(restored.charged_ms, 7)

    def test_budget_survives_successful_restart_and_next_episode(self):
        model = coordinator()
        gap_to_waiting_full(model)
        full_to_verifying(model, NEXT)
        model.elapse(35)
        model.verify(proof(NEXT))
        restored = Coordinator.from_json(model.to_json())
        self.assertEqual(restored.charged_ms, 35)
        self.assertEqual(restored.authority_elapsed_ms, 35)
        restored.begin(replace(observation(binding=NEXT), gap_evidence="gap-2"))
        restored.elapse(5)
        self.assertEqual(restored.charged_ms, 40)
        self.assertEqual(restored.episodes, 2)

    def test_total_budget_exhaustion_blocks_next_child(self):
        model = coordinator(limits=replace(LIMITS, total_ms=25))
        gap_to_waiting_full(model)
        model.elapse(25)
        self.assertEqual(model.reason, "total_budget_exhausted")
        self.assertIsNone(model.plan_child("full", observation("baseline_required", NEXT)))
        self.assertEqual(len(model.children), 1)

    def test_attempt_budget_exhaustion_and_late_publication(self):
        model = coordinator(limits=replace(LIMITS, attempt_ms=30))
        obs = observation("baseline_required")
        model.begin(obs)
        child = model.plan_child("full", obs)
        model.submitted(child.id)
        model.elapse(30)
        self.assertEqual(model.reason, "attempt_budget_exhausted")
        self.assertEqual(child.status, "submitted")  # Timeout never means canceled.
        model.finish(child.id, generation="published-after-stop")
        self.assertEqual(model.attempt.generation, "published-after-stop")
        self.assertEqual(model.status, "stopped")

    def test_authority_lifetime_does_not_reset_when_disabled_or_restored(self):
        model = coordinator(limits=replace(LIMITS, authority_ms=50))
        model.set_enabled(False)
        model.elapse(49)
        restored = Coordinator.from_json(model.to_json())
        restored.set_enabled(True)
        restored.elapse(1)
        self.assertEqual(restored.reason, "authority_expired")
        self.assertEqual(restored.begin(observation()), "stopped")
        self.assertEqual(restored.children, [])

    def test_invalid_elapsed_cannot_refund_budget(self):
        model = coordinator()
        model.begin(observation())
        model.elapse(11)
        for bad in (-1, True, 0.5, float("nan"), float("inf"), "1"):
            with self.subTest(value=bad):
                with self.assertRaises(ValueError):
                    model.elapse(bad)
        self.assertEqual(model.charged_ms, 11)

    def test_snapshot_rejects_budget_refund_inconsistency(self):
        model = coordinator()
        model.begin(observation())
        model.elapse(11)
        document = json.loads(model.to_json())
        document["model"]["charged_ms"] = 0
        with self.assertRaises(ValueError):
            Coordinator.from_json(json.dumps(document))

    def test_failed_attempt_is_locked_against_new_episode(self):
        model = coordinator()
        model.begin(observation())
        child = model.plan_child("recovery", observation())
        model.submitted(child.id)
        model.finish(child.id, outcome="failed")
        model.begin(replace(observation(), gap_evidence="different-gap"))
        self.assertEqual(model.episodes, 1)
        self.assertEqual(model.status, "stopped")

    def test_unknown_submission_never_retries_even_after_enable(self):
        model = coordinator()
        model.begin(observation())
        child = model.plan_child("recovery", observation())
        model.submitted(child.id)
        model.finish(child.id, outcome="unknown")
        model.set_enabled(False)
        model.set_enabled(True)
        self.assertIsNone(model.plan_child("recovery", observation()))
        self.assertEqual(len(model.children), 1)
        self.assertEqual(model.status, "unknown")

    def test_new_gap_after_recovery_or_publication_stops_without_losing_generation(self):
        for published in (False, True):
            with self.subTest(published=published):
                model = coordinator()
                gap_to_waiting_full(model)
                if published:
                    full_to_verifying(model, NEXT)
                    model.verify(replace(observation(binding=NEXT), gap_evidence="gap-2"))
                else:
                    model.plan_child("full", replace(observation(binding=NEXT), gap_evidence="gap-2"))
                self.assertEqual(model.reason, "gap_during_attempt")
                self.assertEqual(model.attempt.generation, "generation-new" if published else "")

    def test_old_applied_and_published_only_are_not_fresh_proofs(self):
        for mutation in ({"freshness": "baseline_required"}, {"applied_generation": "old"},
                         {"generation": "old", "applied_generation": "old"},
                         {"generation": "", "applied_generation": ""},
                         {"binding": BINDING}):
            with self.subTest(mutation=mutation):
                model = coordinator()
                gap_to_waiting_full(model)
                full_to_verifying(model, NEXT)
                model.verify(replace(proof(NEXT), **mutation))
                self.assertEqual(model.status, "stopped")
                self.assertEqual(model.attempt.generation, "generation-new")

    def test_recovery_requires_new_epochs_and_same_identity(self):
        for mutation in ({"producer_epoch": BINDING.producer_epoch},
                         {"queue_epoch": BINDING.queue_epoch},
                         {"continuity_revision": BINDING.continuity_revision},
                         {"editor_session": "other-session"}, {"scope": "other-scope"}):
            with self.subTest(mutation=mutation):
                model = coordinator()
                model.begin(observation())
                child = model.plan_child("recovery", observation())
                model.submitted(child.id)
                model.finish(child.id, new_binding=replace(NEXT, **mutation))
                self.assertEqual(model.reason, "invalid_recovery_binding")
                self.assertEqual(len(model.children), 1)

    def test_binding_changes_block_old_receipt_progress(self):
        for name in asdict(BINDING):
            with self.subTest(field=name):
                model = coordinator()
                full_to_verifying(model)
                model.verify(replace(proof(), binding=replace(BINDING, **{name: "changed"})))
                self.assertEqual(model.reason, "binding_changed")

    def test_owner_change_stops_and_late_receipt_is_only_recorded(self):
        model = coordinator()
        model.begin(observation())
        child = model.plan_child("recovery", observation())
        model.submitted(child.id)
        model.owner_changed("another-owner")
        model.finish(child.id, new_binding=NEXT)
        self.assertEqual(model.status, "unknown")
        self.assertEqual(child.outcome, "succeeded")
        self.assertEqual(model.binding, BINDING)
        self.assertEqual(len(model.children), 1)

    def test_missing_first_gap_and_conflicting_gap_do_not_create_recovery(self):
        model = coordinator()
        model.begin(replace(observation(), gap_evidence=""))
        self.assertEqual(model.reason, "missing_first_gap_evidence")
        model = coordinator()
        model.begin(observation())
        model.begin(replace(observation(), gap_evidence="different-first-gap"))
        self.assertEqual(model.reason, "conflicting_first_gap_evidence")
        self.assertEqual(model.children, [])

    def test_duplicate_episode_after_success_and_new_gap_rules(self):
        model = coordinator()
        gap_to_waiting_full(model)
        full_to_verifying(model, NEXT)
        model.verify(proof(NEXT))
        # New epoch without a new first-gap proof is not a new episode.
        self.assertEqual(model.begin(observation(binding=NEXT)), "stopped")
        self.assertEqual(model.episodes, 1)
        model = coordinator()
        full_to_verifying(model)
        model.verify(proof())
        # Same successful baseline trigger is coalesced, never reissued.
        self.assertEqual(model.begin(observation("baseline_required")), "duplicate")
        self.assertEqual(model.episodes, 1)

    def test_same_gap_old_binding_replay_after_success_is_rejected(self):
        model = coordinator()
        gap_to_waiting_full(model)
        full_to_verifying(model, NEXT)
        model.verify(proof(NEXT))
        self.assertEqual(model.begin(observation()), "stopped")
        self.assertEqual(model.reason, "binding_changed")
        self.assertEqual(model.episodes, 1)

    def test_episode_cap_survives_restart(self):
        model = coordinator(limits=replace(LIMITS, max_episodes=1))
        gap_to_waiting_full(model)
        full_to_verifying(model, NEXT)
        model.verify(proof(NEXT))
        model = Coordinator.from_json(model.to_json())
        model.begin(replace(observation(binding=NEXT), gap_evidence="gap-2"))
        self.assertEqual(model.reason, "episode_allowance_exhausted")
        self.assertEqual(model.episodes, 1)

    def test_query_neither_starts_maintenance_nor_silently_downgrades(self):
        model = coordinator()
        before = model.to_json()
        self.assertEqual(model.query(True, replace(observation(), generation="stored-old")),
                         "freshness_required")
        self.assertEqual(model.query(False, replace(observation(), generation="stored-old")), "stored")
        self.assertEqual(model.query(True, proof()), "fresh")
        self.assertEqual(model.query(True, replace(proof(), applied_generation="old")), "freshness_required")
        self.assertEqual(model.to_json(), before)

    def test_unbound_out_of_order_and_conflicting_results_are_unknown(self):
        model = coordinator()
        model.finish("orphan/full", generation="wrong")
        self.assertEqual(model.status, "unknown")
        model = coordinator()
        model.begin(observation())
        child = model.plan_child("recovery", observation())
        model.finish(child.id, new_binding=NEXT)
        self.assertEqual(model.reason, "completion_without_submission")
        model = coordinator()
        child = gap_to_waiting_full(model)
        model.finish(child.id, new_binding=NEXT)  # Identical receipt is idempotent.
        self.assertEqual(model.state, "waiting_full")
        model.finish(child.id, outcome="failed")
        self.assertEqual(model.reason, "conflicting_child_result")


if __name__ == "__main__":
    unittest.main(verbosity=2)
