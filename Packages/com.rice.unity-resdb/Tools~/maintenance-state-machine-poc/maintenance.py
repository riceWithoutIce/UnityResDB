"""Isolated maintenance policy model. No clocks, filesystem, processes or product adapters."""
from __future__ import annotations

from dataclasses import asdict, dataclass, field
import hashlib
import json


def _ms(value: int) -> int:
    if type(value) is not int or value < 0:
        raise ValueError("time must be a non-negative integer in milliseconds")
    return value


@dataclass(frozen=True)
class Binding:
    project: str
    instance: str
    editor_session: str
    config: str
    scope: str
    profile: str
    producer_epoch: str
    queue_epoch: str
    continuity_revision: str

    def __post_init__(self):
        if any(type(v) is not str or not v for v in asdict(self).values()):
            raise ValueError("all binding fields must be non-empty strings")

    def identity(self):
        return tuple(getattr(self, k) for k in
                     ("project", "instance", "editor_session", "config", "scope", "profile"))

    def continuity(self):
        return self.producer_epoch, self.queue_epoch, self.continuity_revision


@dataclass(frozen=True)
class Limits:
    # All values are supplied by the caller; this POC defines no product defaults.
    wait_ms: int
    attempt_ms: int
    total_ms: int
    max_episodes: int
    authority_ms: int
    stable_ms: int

    def __post_init__(self):
        for value in asdict(self).values():
            _ms(value)
        if not all((self.wait_ms, self.attempt_ms, self.total_ms,
                    self.max_episodes, self.authority_ms)):
            raise ValueError("budgets and episode allowance must be positive")


@dataclass(frozen=True)
class Gate:
    # True means known safe. False means busy/unsafe. None means unknown.
    compile: bool | None
    import_: bool | None
    reload: bool | None
    test: bool | None
    play: bool | None
    closing: bool | None
    service_controls: bool | None
    service_worker: bool | None
    owner: bool | None
    configuration: bool | None

    def __post_init__(self):
        if any(v is not None and type(v) is not bool for v in asdict(self).values()):
            raise ValueError("gate values must be bool or None")

    def safe(self):
        return all(v is True for v in asdict(self).values())


@dataclass(frozen=True)
class Observation:
    binding: Binding
    freshness: str
    gates: Gate
    ready_ms: int
    gap_evidence: str = ""
    generation: str = ""
    applied_generation: str = ""

    def __post_init__(self):
        _ms(self.ready_ms)
        if self.freshness not in ("gap", "baseline_required", "fresh", "pending", "unknown"):
            raise ValueError("unknown freshness label")


@dataclass
class Child:
    id: str
    kind: str
    status: str = "submit_intent"
    outcome: str = ""
    result_binding: Binding | None = None
    generation: str = ""


@dataclass
class Attempt:
    id: str
    key: str
    trigger: str
    origin: Binding
    gap_evidence: str
    phase: str
    elapsed_ms: int = 0
    wait_elapsed_ms: int = 0
    children: list[Child] = field(default_factory=list)
    generation: str = ""


@dataclass
class Coordinator:
    binding: Binding
    owner_id: str
    limits: Limits
    enabled: bool = False
    paused: bool = False
    status: str = "idle"
    reason: str = ""
    authority_elapsed_ms: int = 0
    charged_ms: int = 0
    attempts: list[Attempt] = field(default_factory=list)
    armed_checkpoint: dict | None = None

    @classmethod
    def create(cls, binding, owner_id, limits, enabled=False):
        if type(owner_id) is not str or not owner_id:
            raise ValueError("owner_id is required")
        if type(enabled) is not bool:
            raise ValueError("enabled must be bool")
        return cls(binding, owner_id, limits, enabled)

    @property
    def attempt(self):
        return self.attempts[-1] if self.attempts else None

    @property
    def episodes(self):
        return len(self.attempts)

    @property
    def children(self):
        return [child for attempt in self.attempts for child in attempt.children]

    @property
    def state(self):
        return self.attempt.phase if self.status == "active" else self.status

    def _stop(self, reason, unknown=False):
        self.status = "unknown" if unknown else "stopped"
        self.reason = reason

    def _budget(self):
        if self.status in ("stopped", "unknown"):
            return False
        if self.authority_elapsed_ms >= self.limits.authority_ms:
            self._stop("authority_expired")
        elif self.charged_ms >= self.limits.total_ms:
            self._stop("total_budget_exhausted")
        elif self.status == "active" and self.attempt.elapsed_ms >= self.limits.attempt_ms:
            self._stop("attempt_budget_exhausted")
        elif self.status == "active" and self.attempt.wait_elapsed_ms >= self.limits.wait_ms:
            self._stop("wait_budget_exhausted")
        return self.status not in ("stopped", "unknown")

    def _ready(self, observation):
        return observation.gates.safe() and observation.ready_ms >= self.limits.stable_ms

    def begin(self, observation):
        """Reserve one durable parent before any child. Repeated notifications coalesce."""
        if self.status in ("stopped", "unknown"):
            return self.status
        if self.status == "active":
            if observation.binding != self.binding:
                self._stop("binding_changed")
            elif (self.attempt.phase in ("waiting_recovery", "recovery_submit_intent", "recovery_running") and
                  observation.gap_evidence != self.attempt.gap_evidence):
                self._stop("conflicting_first_gap_evidence")
            elif (self.attempt.phase not in ("waiting_recovery", "recovery_submit_intent", "recovery_running")
                  and observation.freshness == "gap"):
                self._stop("gap_during_attempt")
            return self.state
        if observation.binding != self.binding:
            self._stop("binding_changed")
            return self.state
        if not self._budget():
            return self.state
        if not self.enabled or self.paused:
            return "deferred"
        if observation.freshness == "fresh":
            return "no_work"
        if observation.freshness not in ("gap", "baseline_required"):
            return "deferred"
        if observation.freshness == "gap" and not observation.gap_evidence:
            self._stop("missing_first_gap_evidence")
            return self.state
        payload = [asdict(observation.binding), observation.freshness, observation.gap_evidence]
        key = hashlib.sha256(json.dumps(payload, sort_keys=True).encode()).hexdigest()
        if any(a.key == key for a in self.attempts):
            return "duplicate"
        if self.attempts:
            if self.status != "complete":
                self._stop("prior_attempt_not_successful")
                return self.state
            prior = self.attempts[-1]
            armed = (self.armed_checkpoint is not None and
                     self.armed_checkpoint["attempt_id"] == prior.id and
                     self.armed_checkpoint["binding"] == asdict(observation.binding) and
                     not self.armed_checkpoint["consumed"])
            if (observation.freshness != "gap" or
                    (observation.binding.continuity() == prior.origin.continuity() and not armed) or
                    observation.gap_evidence == prior.gap_evidence):
                self._stop("not_a_new_episode")
                return self.state
        if self.episodes >= self.limits.max_episodes:
            self._stop("episode_allowance_exhausted")
            return self.state
        phase = "waiting_recovery" if observation.freshness == "gap" else "waiting_full"
        self.attempts.append(Attempt(f"episode-{self.episodes + 1}", key,
                                     observation.freshness, observation.binding,
                                     observation.gap_evidence, phase))
        if self.armed_checkpoint is not None:
            self.armed_checkpoint["consumed"] = True
        self.status, self.reason = "active", ""
        return self.state

    def arm_checkpoint(self, checkpoint_id, observation):
        """Arm a later first gap after a successfully verified current baseline."""
        if type(checkpoint_id) is not str or not checkpoint_id:
            raise ValueError("checkpoint_id is required")
        if (self.status != "complete" or observation.binding != self.binding or
                observation.freshness != "fresh" or not self._ready(observation) or
                observation.generation != self.attempt.generation or
                observation.applied_generation != self.attempt.generation):
            return False
        if self.armed_checkpoint is not None:
            # Replaying an old arm never replaces a checkpoint or revives consumed work.
            return (self.armed_checkpoint["id"] == checkpoint_id and
                    self.armed_checkpoint["attempt_id"] == self.attempt.id and
                    not self.armed_checkpoint["consumed"])
        self.armed_checkpoint = {"id": checkpoint_id, "attempt_id": self.attempt.id,
                                 "binding": asdict(self.binding),
                                 "generation": self.attempt.generation, "consumed": False}
        return True

    def plan_child(self, kind, observation):
        """Produce a submit intent, not an executable command or a queue operation."""
        if kind not in ("recovery", "full"):
            raise ValueError("child kind must be recovery or full")
        if self.status != "active" or not self._budget():
            return None
        if observation.binding != self.binding:
            self._stop("binding_changed")
            return None
        attempt = self.attempt
        expected = "recovery" if attempt.phase == "waiting_recovery" else "full"
        if (observation.freshness == "gap" and attempt.phase not in
                ("waiting_recovery", "recovery_submit_intent", "recovery_running")):
            self._stop("gap_during_attempt")
            return None
        if not self.enabled or self.paused or not self._ready(observation):
            return None
        if attempt.phase not in ("waiting_recovery", "waiting_full") or kind != expected:
            return None
        if observation.freshness != ("gap" if kind == "recovery" else "baseline_required"):
            self._stop("unexpected_freshness_before_submit")
            return None
        if kind == "recovery" and observation.gap_evidence != attempt.gap_evidence:
            self._stop("conflicting_first_gap_evidence")
            return None
        if any(child.kind == kind for child in attempt.children):
            self._stop("duplicate_child_intent", unknown=True)
            return None
        child = Child(f"{attempt.id}/{kind}", kind)
        attempt.children.append(child)
        attempt.phase = f"{kind}_submit_intent"
        attempt.wait_elapsed_ms = 0
        return child

    def submitted(self, child_id):
        """Record an observed durable submission; never dispatches or retries."""
        child = self._child(child_id)
        if child is None or self.status in ("stopped", "unknown"):
            return
        if child.status == "submitted":
            return
        if child.status != "submit_intent":
            self._stop("submission_out_of_order", unknown=True)
            return
        child.status = "submitted"
        self.attempt.phase = f"{child.kind}_running"

    def _child(self, child_id):
        child = next((c for c in (self.attempt.children if self.attempt else [])
                      if c.id == child_id), None)
        if child is None:
            self._stop("unbound_child_result", unknown=True)
        return child

    def finish(self, child_id, outcome="succeeded", new_binding=None, generation=""):
        """Observe completion, including after disable/stop; no implicit next child."""
        child = self._child(child_id)
        if child is None:
            return
        if outcome not in ("succeeded", "failed", "unknown"):
            raise ValueError("unknown outcome label")
        if child.status == "terminal":
            if (child.outcome, child.result_binding, child.generation) != (outcome, new_binding, generation):
                self._stop("conflicting_child_result", unknown=True)
            return
        if child.status != "submitted":
            self._stop("completion_without_submission", unknown=True)
            return
        child.status, child.outcome = "terminal", outcome
        child.result_binding, child.generation = new_binding, generation
        if child.kind == "full" and outcome == "succeeded":
            self.attempt.generation = generation  # Preserve publication independently of freshness.
        if self.status in ("stopped", "unknown"):
            return
        if outcome != "succeeded":
            self._stop(f"{child.kind}_{outcome}", unknown=outcome == "unknown")
            return
        if child.kind == "recovery":
            if (new_binding is None or new_binding.identity() != self.binding.identity() or
                    new_binding.producer_epoch == self.binding.producer_epoch or
                    new_binding.queue_epoch == self.binding.queue_epoch or
                    new_binding.continuity_revision == self.binding.continuity_revision):
                self._stop("invalid_recovery_binding")
                return
            self.binding = new_binding
            self.attempt.phase = "waiting_full"
        else:
            if not generation or new_binding is not None:
                self._stop("invalid_full_result")
                return
            self.attempt.phase = "verifying"
        self.attempt.wait_elapsed_ms = 0

    def verify(self, observation):
        if self.status != "active" or not self._budget():
            return self.state
        if observation.binding != self.binding:
            self._stop("binding_changed")
        elif observation.freshness == "gap":
            self._stop("gap_during_attempt")
        elif self.attempt.phase != "verifying":
            self._stop("verification_out_of_order")
        elif (observation.freshness != "fresh" or not self._ready(observation) or
              not self.attempt.generation or observation.generation != self.attempt.generation or
              observation.applied_generation != self.attempt.generation):
            self._stop("fresh_proof_not_bound")
        else:
            self.status, self.attempt.phase = "complete", "complete"
        return self.state

    def query(self, require_fresh, observation):
        """Read-only decision only: cannot create parent/child or silently use stored."""
        if type(require_fresh) is not bool:
            raise ValueError("require_fresh must be bool")
        if observation.binding != self.binding:
            return "binding_rejected"
        if require_fresh:
            bound = (observation.freshness == "fresh" and bool(observation.generation) and
                     observation.generation == observation.applied_generation)
            return "fresh" if bound else "freshness_required"
        return "stored" if observation.generation else "unavailable"

    def elapse(self, ms):
        ms = _ms(ms)
        self.authority_elapsed_ms += ms
        if self.status == "active":
            self.charged_ms += ms
            self.attempt.elapsed_ms += ms
            if self.attempt.phase in ("waiting_recovery", "waiting_full", "verifying"):
                self.attempt.wait_elapsed_ms += ms
        self._budget()

    def set_enabled(self, enabled):
        if type(enabled) is not bool:
            raise ValueError("enabled must be bool")
        self.enabled = enabled

    def set_paused(self, paused):
        if type(paused) is not bool:
            raise ValueError("paused must be bool")
        self.paused = paused

    def owner_changed(self, owner_id):
        if owner_id != self.owner_id:
            self._stop("service_owner_changed", unknown=self.status == "active")

    def to_json(self):
        return json.dumps({"schema": "maintenance_model_fixture_v1", "model": asdict(self)},
                          sort_keys=True, separators=(",", ":"), allow_nan=False)

    @classmethod
    def from_json(cls, source):
        """Restore trusted model snapshots. Active restore is conservatively UNKNOWN."""
        document = json.loads(source)
        if set(document) != {"schema", "model"} or document["schema"] != "maintenance_model_fixture_v1":
            raise ValueError("unsupported snapshot")
        model = document["model"]
        model["binding"] = Binding(**model["binding"])
        model["limits"] = Limits(**model["limits"])
        for attempt in model["attempts"]:
            attempt["origin"] = Binding(**attempt["origin"])
            for child in attempt["children"]:
                if child["result_binding"] is not None:
                    child["result_binding"] = Binding(**child["result_binding"])
            attempt["children"] = [Child(**c) for c in attempt["children"]]
        model["attempts"] = [Attempt(**a) for a in model["attempts"]]
        result = cls(**model)
        _ms(result.authority_elapsed_ms)
        _ms(result.charged_ms)
        for attempt in result.attempts:
            _ms(attempt.elapsed_ms)
            _ms(attempt.wait_elapsed_ms)
        if result.charged_ms != sum(a.elapsed_ms for a in result.attempts):
            raise ValueError("inconsistent persisted budget")
        if result.status == "active":
            result._stop(f"restart_unresolved_parent:{result.attempt.phase}", unknown=True)
        result._budget()
        return result
