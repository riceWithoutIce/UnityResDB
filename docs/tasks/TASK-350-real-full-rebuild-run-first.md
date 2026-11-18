# TASK-350: Real Full Rebuild run-first realignment

## Status

`PLAN_ALIGNED / FIRST_CONFIGURED_SCOPE_BASELINE_REVIEWED` (2026-11-17)

TASK-351 passed for the installed TASK-319 distribution and current Goods scope;
[TASK-353](TASK-353-goods-full-baseline-review.md) closed the saved-evidence review.
No Full blocker triggered TASK-352. This is a scoped snapshot baseline, with partial
phase timing and freshness still `unavailable / observation_gap`; it does not establish
latest-source deployment, whole-project support or an optimization improvement.

This card replaces the recent fragmented field sequence as the planning entry point.
It supersedes TASK-306's execution ordering while preserving TASK-306's historical
evidence and documentation.
It does not resume any stopped attempt and does not authorize Unity, Service, MCP,
scope, profile, Recovery, Full Rebuild, resource, package, or process operations.

## Problem

The current evidence is split between local contracts, ResdbTest_0 smoke slices, ZT
bounded Goods evidence, and historical performance attempts. It proves useful pieces,
but it does not answer the first product question: can the normal Full Rebuild route
run successfully in a real project, and what is its real baseline cost?

Without that baseline, parser, queue, publication, Animation, or performance work
cannot be judged by real user value. A synthetic fixture or a repeated single-resource
test must not substitute for the normal project path.

## Direction

Use `F:/work/ZT/Client` as the canonical real-project target. Use ResdbTest_0 only as
a developer smoke and regression project. A Full Rebuild means a complete rebuild of
the project's currently configured scope; it does not silently expand to all `Assets`.

The first real run is an operability and measurement baseline. It must establish that
the product can start, process, publish, and close normally. The measured duration is
recorded as a baseline; no 60-second gate or performance PASS is attached to this run.

## New work sequence

| Planned task | Purpose | Current state |
| --- | --- | --- |
| TASK-351 | Fresh ZT read-only admission and one normal Full Rebuild on the live configured scope | PASS / closed: installed TASK-319, Goods scope, 2026-11-17 |
| TASK-352 | Repair only the first concrete blocker from TASK-351, then perform one independent rerun | Not triggered; no Full blocker observed |
| TASK-353 | Independent review of the successful or terminal baseline: wall time, phases, resources, coverage, publication and cleanup | PASS / closed for the captured Goods baseline; phase timing partial, freshness not proved |
| Later optimization | Compare an implementation change against the TASK-353 baseline using the same real scope and route | Deferred until operability baseline exists |
| Later AnimationClip matrix | Validate real `.anim` behavior in ZT after the route is operational | Deferred; do not repeat TASK-324 evidence |
| Separate capability task | Add and field-validate `.controller` / AnimatorController support if required | Outside current formal route |

## TASK-351 field envelope

1. Recheck the live Unity instance, project path, Unity version, package/runtime
   binding, current scope/profile, Service ownership/readiness and existing generation.
2. Preserve the current project and historical evidence. Do not infer live state from
   stale `Library/ResDB` files whose owner, status and scope records come from different
   captured epochs.
3. Use the ordinary Project Control Full Rebuild entry. Do not use Custom Tools,
   `resdb_automation_v1`, synthetic resource copies, private control-file edits, or a
   replacement endpoint.
4. Record the complete run: admission, command/claim, phase timings, processed and
   expected counts, coverage, memory/CPU observations already exposed by the product,
   publication/active-generation receipt, terminal state, worker exit and cleanup.
5. Treat a failure as a diagnostic result. Preserve the first failure and stop; do not
   retry or tune parameters inside the same attempt.

The first run's success criteria are operational: a complete configured-scope result,
atomic publication, coherent query binding and normal owned-resource closure. A run
that publishes partially, leaves recovery pending, or leaks an owned worker/lock is
not a successful baseline even if some rows were produced.

## Frozen and reclassified work

- TASK-340 through TASK-349 remain immutable historical evidence and are reclassified
  as ResdbTest_0 smoke, local route, freshness-diagnosis, or narrow resource evidence.
  They do not represent the ZT Full Rebuild baseline.
- TASK-324 remains the existing bounded ZT Goods Material/AnimationClip milestone; do
  not repeat its scope replacement, Full, or ten-query sequence for this realignment.
- TASK-325 through TASK-329 Animation/maintenance slices stay closed at their recorded
  live outcomes. Do not resume a stopped Animation save or reuse its old oracle.
- TASK-090, TASK-106 and other historical ZT performance attempts remain immutable;
  their failures and cancelled budgets are diagnostic history, not a new run budget.
- Optional package and Custom Tools decisions remain closed. AnimatorController is
  not covered by the current formal Material/Animation route.

## Acceptance boundary

This card is complete when the task sequence, ownership and evidence boundaries are
documented. It makes no claim about current Full Rebuild operability, performance,
freshness, Animation, AnimatorController or release readiness.

## Next action

The first configured-scope Full and its independent review are complete. Preserve the
baseline. Next investigate the captured heartbeat gap separately, initially offline;
define a concrete scope/version/measurement envelope before any broader run or
optimization comparison. This planning update opens no additional field operation.
