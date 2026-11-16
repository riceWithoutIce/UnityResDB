# TASK-219: Local phase2 proof construction repair

## Status

LOCAL ONLY / PASS — 2026-11-06. This task repairs the evidence-tool construction
mistake found after TASK-218. It does not reconnect to Unity, read the target
project, submit Recovery or Full, or alter any product state.

## Finding

TASK-218 constructed `proof-phase-2.json` by reading `old_producer.build_epoch`.
The producer schema has no `build_epoch`; the authoritative old value is the
phase-1 gate's `build_epoch`, also pinned in the prepared configuration.

## Repair and boundary

`repair_phase2_proof.py` accepts a sealed phase-1 gate and a separately captured
phase-2 freshness proof. It validates both shapes and bindings, copies only the
phase-1 generation/build epoch into a phase-2 gate, and refuses to synthesize
freshness or read any producer build epoch. The script writes only under this
task-owned artifact directory.

## Validation

The script was run against TASK-218's sealed `live-gates/phase-1.json` and the
sealed phase-2 freshness object from `proof-phase-2.json`. The resulting gate
was then checked with the reviewed TASK-217 `driver.gate_check` in an offline
Python process. It passed the phase-2 schema, generation, unchanged old
build_epoch, identity, baseline_required state and recovered epoch checks.

No live process, Unity project, MCP bridge, runtime, target file or product
control was accessed or changed.
