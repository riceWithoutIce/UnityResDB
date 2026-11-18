# TASK-362: Maintenance file reconciliation POC

## Status

`PASS / VERIFIED / ISOLATED_FAKE_QUEUE_ONLY` — 2026-11-17.

- Parent / authorized stage: TASK-360 → TASK-361 repository POC; continued local
  implementation and meaningful failure validation, no field effects.
- Canonical TASK-362 was absent from current and all reachable historical task
  paths before creation. TASK-361 historic acceptance/results remain unchanged.

## Execution Profiles

- Execution mode: subagent.
- Coder: `resdb.coder.standard`; Verifier: `resdb.verifier.standard`.
- Reasoning: inherited at dispatch; no separate override. Actual dispatched
  model/reasoning metadata unavailable, not inferred from Profile labels.
- Selection: one bounded local writer, followed by stable read-only verification.

## Objective

Exercise the minimal real-file parent/child submission reconciliation seams under
an explicitly owned temporary fixture root, including interruption and rebuilding
objects. Preserve the original pure-model tests and conservative default restore.
Add the explicit armed-checkpoint path for a first new gap after direct-baseline
success in the same continuity identity. Do not turn fake queue semantics into a
production protocol or claim a cross-file exactly-once transaction.

## Scope

- POC `maintenance.py`: additive armed checkpoint, no old test oracle removal.
- New `fixture_store.py` and `test_fixture_store.py`; POC README extension.
- This task card and new immutable evidence root.
- Protected: all actual Unity/ZT/Service processes, projects, product Editor/Service
  source/protocols/configs, runtime/distribution/installed packages, previous
  evidence and unrelated dirty work. No network, front-end input or focus effects.
- Temporary resources: `OwnedSandbox` exclusively creates its parent temporary
  directory and fixture child roots; each unittest context owns cleanup. No
  external directory adoption, arbitrary root deletion, background process, lock,
  listener or subscription. Sources and evidence remain for review.

## Authorization envelope

- Source: parent/user continued repository-only POC, TASK-362 dispatch.
- Permitted: isolated Python implementation, owned local fake file creation,
  narrow debugging/fault tests and documentation/evidence.
- Important new external effects: none. Real production wiring is excluded.
- Ordinary in-scope corrections and independent local review remain authorized;
  no separate user UI action or decisive information is required.
- Escalate only product semantics/integration, protected state or actual external
  effects beyond this model. No live attempt is opened or historical grant reset.

## Constraints

- Fixed child ID is durably in the parent snapshot before exclusive fake request
  creation. Existing ID is accepted only for complete bound/hash-identical content.
- Missing/partial/orphan/drift/owner/read/clock ambiguity must stop, not recreate
  a presumed-unsent original command. Restore only observes the original ID.
- `Coordinator.from_json` active→UNKNOWN remains the default. Fake adapter restore
  is explicit and requires all original file bindings to be explainable.
- Budgets/authority accumulate through durable synthetic clock checkpoints with
  no restart refund; stale live handles cannot overwrite rebuilt state.
- Query is read-only; disable/stop never infer cancellation of in-flight work.
- All inherited binding/fresh/gap/one-child-per-kind rules remain.
- Parent is sole writer until stable handoff; Verifier remains read-only.

## Non-goals

Real Service/Unity/gateway integration, reserved-ID production protocol,
multi-process concurrency/security, actual system clock trust, power-loss/kernel
crash guarantees, directory-fsync, untrusted codec, worker cancellation,
installation/publication, performance or true production exactly-once execution.

## Acceptance Criteria

- [x] Original 28 tests pass with unchanged oracles/default active restore.
- [x] Real temporary request/ack/result/snapshot files at interruption boundaries
  reconcile one fixed ID or stop UNKNOWN without creating replacement requests.
- [x] Missing/orphan/partial/drift/owner/read errors, invalid clock inputs and
  unexplainable parent/snapshot do not write or resubmit during failed restore.
- [x] Complete idempotent request/results do not duplicate work; conflict stops.
- [x] Rebuilt objects preserve/add budgets; old object and changed-snapshot writes
  are rejected within the single-process exclusive fixture lifecycle.
- [x] Direct-baseline success+valid armed checkpoint permits first new gap in the
  same continuity; missing/old/consumed arm, replay or again-gap does not bypass STOP.
- [x] Query leaves bytes unchanged; disable/stop preserve original work and late
  publication while preventing new child commands.
- [x] Illegal root and reparse tests preserve external sentinel; temporary cleanup
  belongs to the test context. No production/live effects.
- [x] Planner records one consolidated stable read-only Verifier verdict.

## Gate Classification

- Functional gates: acceptance above and combined focused suite pass.
- External prerequisites: none for fixture tests; no field operation admitted.
- Warnings: fake clock/gates/results are trusted fixtures, not live facts.
- Coder verdict: `PASS`; evidence: `COMPLETE_FOR_ISOLATED_FILE_FIXTURE`.

## Verification

```powershell
# workdir: Packages/com.rice.unity-resdb/Tools~/maintenance-state-machine-poc
python -B -m unittest -v test_maintenance test_fixture_store
```

Python 3.13.0a6 already installed, no dependencies or SDK changes. 54 tests pass
(28 old + 26 new), suite 4.881s on the initial run. Real filesystem interruptions
are injected exceptions at selected boundaries, followed by construction of new
objects over those files; no actual process kill or machine crash was tested.
One deterministic mocked Windows reparse check always runs; the optional real
symlink branch runs only when OS permission allows its creation.

## Result

Implemented fixed-ID/hash request/ack/result fixture files, owned-root validation,
exclusive request creation, per-file snapshot replacement, read/restart reconciliation,
stale handle retirement and digest-before-save protection. Parent-only/intent-only
missing request, partial files and leftover snapshot temp return `FixtureUnknown`.
Complete request-before-ack waits for an explicit fake ack; bound result-before-model
confirmation is absorbed once. No scan of source/external directories occurs.

Added explicit armed checkpoint to the model only after current complete fresh
proof; parent reservation consumes it. The old same-continuity-without-arm rejection
test is preserved and reinforced by a new file oracle. All old 28 tests unchanged.
Initial self-check passed 54/54, no observed failure was discarded or relabeled.

Production compatibility remains absent: real Recovery/Full enqueue create GUIDs
internally; fixed/slot public readers do not expose this fake reserved-ID lifecycle.
Service per-ID receipts and hash checks supply some building blocks, while original
submission ambiguity and reliable busy/reload/test evidence still need design.
No existing protocol/Editor/Service source was changed to bridge these gaps.

Clock identity and checkpoints are explicitly injected; restart adds their delta,
but actual monotonic/boot/downtime authority is not implemented. Each snapshot file
replace is not a cross-file transaction; handle invalidation/digest check is a
single-process fixture exclusion rule, not a multi-process CAS/lease guarantee.
Temporary contexts clean their own files normally; no test workers remain running.

Evidence: [Coder Result](../../.codex-artifacts/task362-maintenance-file-reconcile-20261117-181019/Result.md).

## Next

This isolated file-reconciliation slice is complete after narrow repair and focused
independent recheck. Next production integration needs a reserved-ID submission and
per-ID request/result verification seam, trusted busy/lifecycle reports and real
clock/downtime accounting. No live operation or release follows automatically.

## Narrow submit-path repair — 2026-11-17

The independent [Verifier](../../.codex-artifacts/task362-verifier-20261117-181634/Result.md)
returned `CHANGES_REQUIRED_LOCAL_FIXTURE` despite the 54 passing initial tests:
existing-child submit ignored a changed Observation binding; a new Full could be
written after its completed Recovery request disappeared. Both original findings,
counterexamples and initial results remain unchanged in evidence.

Coder repaired `FixtureStore.submit` only: it reconciles the complete existing
ledger before any new child mutation/write and applies current binding/gap model
guards even when returning the original child ID. Gap-specific begin checks are
used only for an active gap Observation, retaining valid waiting_full baseline
observations and disabled/stopped work observation. No production changes.

Five additive tests cover changed config/scope/profile/session/instance replay,
disable+changed binding, changed first-gap evidence, new gap during Full for either
submitted kind, and missing/drifted predecessor request/ack/result. Original 54
oracles remain. Combined suite passes 59 tests in 8.146s, exit 0; raw stdout and
new stable hashes: [Repair Result](../../.codex-artifacts/task362-submit-repair-20261117-181937/Result.md).
The 57-test intermediate pass is retained separately; two additional gap guards
were then added before the final 59-test pass. Status remains
`CODER_REPAIR_PASS / FOCUSED_REVERIFICATION_PENDING` until the original Verifier
checks these findings and necessary regressions.

## Final focused verification

`PASS_ISOLATED_FAKE_QUEUE_FILES / ORIGINAL_FINDINGS_CLOSED`. Original two
counterexamples independently passed with the corrected expectations: changed
binding stops without advancing late Recovery, and missing predecessor evidence
raises FixtureUnknown without creating Full or changing remaining file bytes.
Necessary adjacent binding/gap/missing/drift regressions passed. The combined
59-test suite passed in 5.985s (exit 0); old 28-test source hash remains unchanged.
Final source hashes matched the repair handoff. Original CHANGES_REQUIRED and its
counterexamples remain immutable; they describe the earlier snapshot correctly.

Verifier used inherited dispatch/reasoning; actual model metadata unavailable.
No source, configuration, earlier evidence or task card was modified by Verifier.
All fixture contexts were cleaned normally; no persistent test processes remain.
Fake gateway, injected clocks/gates/receipts, single-process lifecycle and no
cross-file/power-loss transaction guarantees remain explicit limits. No production
submission or Unity freshness acceptance is implied.

[Focused recheck and evidence](../../.codex-artifacts/task362-recheck-20261117-182318/Result.md).
