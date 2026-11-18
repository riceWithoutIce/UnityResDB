"""TASK-362: single-writer, owned-temp-directory fake queue reconciliation only."""
from __future__ import annotations

from dataclasses import asdict
import hashlib
from functools import wraps
import json
import os
from pathlib import Path
import re
import stat
import tempfile
import uuid

from maintenance import Binding, Coordinator


class FixtureUnknown(RuntimeError):
    """The fixture cannot safely continue. No submission retry is implied."""


class SimulatedCrash(RuntimeError):
    pass


def _boundary(method):
    @wraps(method)
    def checked(self, *args, **kwargs):
        try:
            return method(self, *args, **kwargs)
        except FixtureUnknown:
            self.blocked = True
            raise
        except (OSError, ValueError, TypeError, KeyError) as error:
            self.blocked = True
            raise FixtureUnknown(f"fixture operation cannot continue: {error}") from error
    return checked


def _canonical(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"),
                      allow_nan=False).encode("utf-8")


def _hash(data):
    return hashlib.sha256(data).hexdigest()


def _pack(payload):
    return _canonical({"payload": payload, "sha256": _hash(_canonical(payload))})


def _no_links(path):
    for part in (path, *path.parents):
        try:
            info = os.lstat(part)
        except FileNotFoundError:
            continue
        if stat.S_ISLNK(info.st_mode) or getattr(info, "st_file_attributes", 0) & 0x400:
            raise FixtureUnknown("symlink/reparse ancestor rejected")


class OwnedSandbox:
    """Creates its own exclusive temporary parent; never adopts an arbitrary path."""
    def __init__(self):
        self._temporary = tempfile.TemporaryDirectory(prefix="resdb-maintenance-fixture-")
        self._path = Path(self._temporary.name).absolute()
        self._token = uuid.uuid4().hex
        self._handles = {}
        self._closed = False
        _no_links(self._path)

    @property
    def path(self):
        return self._path

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self._closed = True
        self._temporary.cleanup()

    def _root(self, name):
        if self._closed or type(name) is not str or not re.fullmatch(r"[a-z0-9][a-z0-9-]{0,40}", name):
            raise FixtureUnknown("root must be one fixture child name of a live owned sandbox")
        root = self.path / name
        _no_links(root)
        if root.parent != self.path or self.path.resolve() != self.path or root.resolve() != root:
            raise FixtureUnknown("fixture containment failed")
        return root

    def _activate(self, name):
        token = uuid.uuid4().hex
        self._handles[name] = token
        return token


class FixtureStore:
    """Owns one fake root. Rebuilding a Store invalidates its previous live handle."""
    def __init__(self, sandbox, name, owner_id, clock_id, now_ms):
        if not isinstance(sandbox, OwnedSandbox):
            raise FixtureUnknown("an OwnedSandbox created by this harness is required")
        if not owner_id or not clock_id or type(now_ms) is not int or now_ms < 0:
            raise FixtureUnknown("explicit owner and nonnegative clock checkpoint required")
        self.sandbox, self.name = sandbox, name
        self.root = sandbox._root(name)
        self.handle = sandbox._activate(name)
        self.owner_id, self.clock_id, self.now_ms = owner_id, clock_id, now_ms
        self.model = None
        self.ledger = {}
        self.revision = 0
        self._snapshot_hash = None
        self.blocked = False
        self.fault_at = None

    @classmethod
    def create(cls, sandbox, name, model, owner_id, clock_id, now_ms):
        store = cls(sandbox, name, owner_id, clock_id, now_ms)
        if model.owner_id != owner_id:
            raise FixtureUnknown("model owner mismatch")
        try:
            store.root.mkdir()  # Exclusive new child; never adopt/overwrite an existing root.
            store.model = model
            store._exclusive("owner.json", store._owner())
            store._save()
        except (OSError, ValueError) as error:
            raise FixtureUnknown(f"fixture creation failed: {error}") from error
        return store

    @classmethod
    def load(cls, sandbox, name, owner_id, clock_id, now_ms):
        store = cls(sandbox, name, owner_id, clock_id, now_ms)
        try:
            if store._read("owner.json")[0] != store._owner():
                raise FixtureUnknown("owner marker mismatch")
            payload, fingerprint = store._read("snapshot.json")
            if set(payload) != {"schema", "owner", "clock", "revision", "model", "ledger"}:
                raise FixtureUnknown("invalid snapshot fields")
            if payload["schema"] != "isolated_fake_queue_v1" or payload["owner"] != owner_id:
                raise FixtureUnknown("snapshot identity mismatch")
            checkpoint = payload["clock"]
            if (set(checkpoint) != {"id", "ms"} or checkpoint["id"] != clock_id or
                    type(checkpoint["ms"]) is not int or checkpoint["ms"] < 0 or
                    now_ms < checkpoint["ms"]):
                raise FixtureUnknown("clock identity/backward/missing checkpoint")
            raw_model = json.loads(payload["model"])["model"]
            store.model = Coordinator.from_json(payload["model"])
            store.ledger = payload["ledger"]
            store.revision = payload["revision"]
            store._snapshot_hash = fingerprint
            if type(store.revision) is not int or store.revision < 1:
                raise FixtureUnknown("invalid snapshot revision")
            store._inventory()
            store._validate_records()
            if raw_model["status"] == "active":
                if not store.model.attempt or not store.model.attempt.children:
                    raise FixtureUnknown("unresolved parent has no original child")
                # Only this adapter's fully matched original records permit this transition.
                store.model.status, store.model.reason = "active", ""
            store.model.elapse(now_ms - checkpoint["ms"])
            store._reconcile()
            store._save()
            return store
        except (OSError, ValueError, TypeError, KeyError) as error:
            store.blocked = True
            raise FixtureUnknown(f"fixture restore failed: {error}") from error

    def _owner(self):
        return {"schema": "owned_fake_fixture_v1", "sandbox": self.sandbox._token,
                "name": self.name, "owner": self.owner_id}

    def _guard(self):
        if (self.blocked or self.sandbox._closed or
                self.sandbox._handles.get(self.name) != self.handle):
            raise FixtureUnknown("blocked or retired fixture handle")
        if self.sandbox._root(self.name) != self.root:
            raise FixtureUnknown("fixture root changed")

    def _fail(self, reason):
        self.blocked = True
        raise FixtureUnknown(reason)

    def _hit(self, stage):
        if self.fault_at == stage:
            self.blocked = True
            raise SimulatedCrash(stage)

    def _path(self, filename):
        self._guard()
        if Path(filename).name != filename or "/" in filename or "\\" in filename:
            self._fail("invalid fixture filename")
        path = self.root / filename
        _no_links(path)
        return path

    def _read(self, filename):
        path = self._path(filename)
        with path.open("rb") as source:
            data = source.read(1024 * 1024 + 1)
        if len(data) > 1024 * 1024:
            self._fail("fixture record too large")
        envelope = json.loads(data)
        if (set(envelope) != {"payload", "sha256"} or
                envelope["sha256"] != _hash(_canonical(envelope["payload"]))):
            self._fail("fixture record hash mismatch")
        return envelope["payload"], _hash(data)

    def _exclusive(self, filename, payload):
        path = self._path(filename)
        data = _pack(payload)
        try:
            with path.open("xb") as target:
                if self.fault_at == "during_request_write" and filename.endswith(".request.json"):
                    target.write(data[:len(data) // 2])
                    target.flush()
                    os.fsync(target.fileno())
                    self._hit("during_request_write")
                target.write(data)
                target.flush()
                os.fsync(target.fileno())
        except FileExistsError:
            # Same ID is accepted only as a complete identical record, never overwritten.
            if self._read(filename)[0] != payload:
                self._fail("conflicting existing fixture record")

    def _save(self):
        self._guard()
        if self._read("owner.json")[0] != self._owner() or self.model.owner_id != self.owner_id:
            self._fail("fixture owner changed")
        if self._snapshot_hash is not None:
            if self._read("snapshot.json")[1] != self._snapshot_hash:
                self._fail("snapshot changed since this fixture handle read it")
        self._inventory()
        payload = {"schema": "isolated_fake_queue_v1", "owner": self.owner_id,
                   "clock": {"id": self.clock_id, "ms": self.now_ms},
                   "revision": self.revision + 1, "model": self.model.to_json(),
                   "ledger": self.ledger}
        temporary = self._path("snapshot.pending")
        try:
            with temporary.open("xb") as target:
                target.write(_pack(payload))
                target.flush()
                os.fsync(target.fileno())
            self._hit("after_snapshot_temp")
            os.replace(temporary, self._path("snapshot.json"))
            self.revision += 1
            self._snapshot_hash = _hash(_pack(payload))
        except OSError as error:
            self._fail(f"snapshot save failed: {error}")

    @staticmethod
    def _filename(child_id, suffix):
        return f"child-{_hash(child_id.encode())}.{suffix}.json"

    def _inventory(self):
        self._guard()
        allowed = {"owner.json", "snapshot.json"}
        for child_id in self.ledger:
            allowed.update(self._filename(child_id, suffix) for suffix in ("request", "ack", "result"))
        # Only the owned flat fixture directory, never an external/source/production tree.
        for entry in self.root.iterdir():
            if entry.name not in allowed:
                self._fail("orphan, pending snapshot or foreign fixture entry")
            _no_links(entry)
            if not entry.is_file():
                self._fail("fixture entry is not a regular file")

    def _request(self, attempt, child):
        binding = attempt.origin
        if child.kind == "full":
            recovery = next((c for c in attempt.children if c.kind == "recovery"), None)
            if recovery is not None:
                if recovery.outcome != "succeeded" or recovery.result_binding is None:
                    self._fail("full has no successful bound Recovery")
                binding = recovery.result_binding
        return {"schema": "fake_request_v1", "owner": self.owner_id,
                "parent_id": attempt.id, "parent_key": attempt.key,
                "child_id": child.id, "kind": child.kind, "binding": asdict(binding)}

    def _records(self, attempt, child):
        request = self._request(attempt, child)
        request_hash = _hash(_canonical(request))
        if self.ledger.get(child.id) != request_hash:
            self._fail("parent child hash binding mismatch")
        if self._read(self._filename(child.id, "request"))[0] != request:
            self._fail("request drift")
        ack = {"schema": "fake_ack_v1", "owner": self.owner_id,
               "child_id": child.id, "request_hash": request_hash}
        ack_path = self._path(self._filename(child.id, "ack"))
        ack_present = ack_path.exists()
        if ack_present and self._read(ack_path.name)[0] != ack:
            self._fail("ack drift")
        if not ack_present and child.status != "submit_intent":
            self._fail("recorded acknowledgement disappeared")
        result_path = self._path(self._filename(child.id, "result"))
        result = self._read(result_path.name)[0] if result_path.exists() else None
        if result is not None:
            if (not ack_present or set(result) != {"schema", "owner", "child_id", "request_hash",
                                                  "outcome", "new_binding", "generation"} or
                    result["schema"] != "fake_result_v1" or result["owner"] != self.owner_id or
                    result["child_id"] != child.id or result["request_hash"] != request_hash):
                self._fail("result binding mismatch")
            if result["outcome"] not in ("succeeded", "failed", "unknown"):
                self._fail("invalid result outcome")
        if child.status == "terminal":
            expected_binding = asdict(child.result_binding) if child.result_binding is not None else None
            if (result is None or (result["outcome"], result["new_binding"], result["generation"]) !=
                    (child.outcome, expected_binding, child.generation)):
                self._fail("terminal result disappeared or conflicts")
        return ack_present, result

    def _validate_records(self):
        children = [c for a in self.model.attempts for c in a.children]
        if set(self.ledger) != {c.id for c in children} or len(children) != len(self.ledger):
            self._fail("orphan or duplicated child ledger")
        for attempt in self.model.attempts:
            for child in attempt.children:
                self._records(attempt, child)

    def _reconcile(self):
        self._inventory()
        self._validate_records()
        if self.model.attempt is None:
            return
        for child in self.model.attempt.children:
            ack, result = self._records(self.model.attempt, child)
            if ack and child.status == "submit_intent" and self.model.status not in ("stopped", "unknown"):
                self.model.submitted(child.id)
            if result is not None and child.status == "submitted":
                binding = Binding(**result["new_binding"]) if result["new_binding"] is not None else None
                self.model.finish(child.id, result["outcome"], binding, result["generation"])

    def _advance(self, now_ms):
        self._guard()
        if type(now_ms) is not int or now_ms < self.now_ms:
            self._fail("clock checkpoint missing or backward")
        self.model.elapse(now_ms - self.now_ms)
        self.now_ms = now_ms

    @_boundary
    def begin(self, observation, now_ms):
        self._advance(now_ms)
        result = self.model.begin(observation)
        self._save()
        self._hit("after_parent_snapshot")
        return result

    @_boundary
    def submit(self, kind, observation, now_ms):
        self._advance(now_ms)
        # Revalidate the entire original chain before reserving or writing any new child.
        self._reconcile()
        existing = next((c for c in (self.model.attempt.children if self.model.attempt else [])
                         if c.kind == kind), None)
        if existing is not None:
            # Reusing an ID must still observe current binding/gap policy. Disabled or
            # stopped parents can retain/observe this original work without dispatching.
            if self.model.status == "active" and observation.freshness == "gap":
                self.model.begin(observation)  # Includes changed first-gap evidence in-flight.
            self.model.plan_child(kind, observation)
            self._save()
            return existing.id
        child = self.model.plan_child(kind, observation)
        if child is None:
            self._save()
            return None
        request = self._request(self.model.attempt, child)
        self.ledger[child.id] = _hash(_canonical(request))
        self._save()
        self._hit("after_intent_snapshot")
        self._exclusive(self._filename(child.id, "request"), request)
        self._hit("after_request_create")
        self._ack(child)
        self._hit("after_ack_create")
        self.model.submitted(child.id)
        self._save()
        self._hit("after_ack_snapshot")
        return child.id

    def _current_child(self, child_id):
        child = next((c for c in (self.model.attempt.children if self.model.attempt else [])
                      if c.id == child_id), None)
        if child is None:
            self._fail("unbound fixture child")
        return child

    def _ack(self, child):
        self._records(self.model.attempt, child)
        ack = {"schema": "fake_ack_v1", "owner": self.owner_id,
               "child_id": child.id, "request_hash": self.ledger[child.id]}
        self._exclusive(self._filename(child.id, "ack"), ack)

    @_boundary
    def acknowledge(self, child_id, now_ms):
        self._advance(now_ms)
        self._ack(self._current_child(child_id))
        self._reconcile()
        self._save()

    @_boundary
    def result(self, child_id, outcome, new_binding, generation, now_ms):
        self._advance(now_ms)
        child = self._current_child(child_id)
        ack, _ = self._records(self.model.attempt, child)
        if not ack:
            self._fail("result before original request acknowledgement")
        result = {"schema": "fake_result_v1", "owner": self.owner_id, "child_id": child_id,
                  "request_hash": self.ledger[child_id], "outcome": outcome,
                  "new_binding": asdict(new_binding) if new_binding is not None else None,
                  "generation": generation}
        self._exclusive(self._filename(child_id, "result"), result)
        self._hit("after_result_create")
        self._reconcile()
        self._save()
        self._hit("after_result_snapshot")

    @_boundary
    def observe(self, now_ms):
        self._advance(now_ms)
        self._reconcile()
        self._save()

    @_boundary
    def verify(self, observation, now_ms):
        self._advance(now_ms)
        self._reconcile()
        result = self.model.verify(observation)
        self._save()
        return result

    @_boundary
    def arm_checkpoint(self, checkpoint_id, observation, now_ms):
        self._advance(now_ms)
        result = self.model.arm_checkpoint(checkpoint_id, observation)
        self._save()
        return result

    @_boundary
    def set_enabled(self, enabled, now_ms):
        self._advance(now_ms)
        self.model.set_enabled(enabled)
        self._save()

    @_boundary
    def stop(self, now_ms):
        self._advance(now_ms)
        self.model._stop("fixture_user_stop")
        self._save()

    @_boundary
    def query(self, require_fresh, observation):
        self._guard()
        return self.model.query(require_fresh, observation)
