# TASK-351: ZT real Full Rebuild baseline

## Status

`PASS_REAL_FULL_BASELINE / CLOSED_FOR_DECLARED_SCOPE` (2026-11-17)

## Closure — 2026-11-17

One user-submitted normal Full Rebuild passed on `F:/work/ZT/Client`, Unity
`2022.3.47f1`, installed **TASK-319 package/runtime**, profile `formal_base/v1`,
scope `Assets/GameResources/Art/Scenes/Goods`, excludes empty, safety budget 300 s.
This does not establish that current development-repository changes were deployed.

- Command `d23492d3-0f63-4489-acf7-7e0b452478b0`; one launch and one Worker.
- Manifest/indexed records 101; supported resources 41/41 complete (33 Material,
  8 Animation); 60 records excluded by resource type.
- Worker elapsed 2180 ms, peak Working Set 86,822,912 bytes (~82.8 MiB).
  Claim to completion is about 3 s using second-resolution timestamps.
- Generation `80bac032-cf3e-45ed-ad4c-89cae481987d` matches the published result,
  lifecycle, active pointer, terminal ack binding, formal status and one bounded
  stored Material search. Full GetBase/dependency/reference semantics were not tested.
- Worker exited, claim retired, locks released, formal staging empty; Service remains
  running. All 764 protected file hashes match; 18 historical metadata records match.
- Freshness remains `unavailable / observation_gap`; the recorded
  `heartbeat_interval_exceeded` occurred before this Full's claim. Continuous freshness
  is not accepted. Complete phase timing is partial because the observer stopped early;
  saved direct terminal records establish publication and closure.

[Field result](../../.codex-artifacts/task351-zt-real-full-20261117-102149/Result.md)
and [TASK-353 independent baseline review](TASK-353-goods-full-baseline-review.md)
preserve the evidence and limits. The prior missing-instance, missing-tools and stale
Editor-state STOPs remain separate attempts; none submitted a Full.
TASK-352 is not triggered because no Full execution blocker was observed.

## Original execution envelope

This card is the next execution unit after TASK-350. It is a new independent field
attempt; it does not resume TASK-090, TASK-106, TASK-312, TASK-323, TASK-324, or any
ResdbTest_0 attempt.

## Objective

Answer the first product question in the real user environment:

> Can the normal ResDB Full Rebuild route start, process the currently configured
> scope, publish a complete queryable Base, and close its owned resources normally?

Record the resulting wall time and exposed phase metrics as a real baseline. This run
does not claim a performance target or compare optimizations.

## Target

- Project: `F:/work/ZT/Client`
- Unity version: must be read from the live instance; the historical project pin is
  `2022.3.47f1`, but it is not assumed current.
- Route: the normal Project Control Full Rebuild / First Full Index entry.
- Scope: whatever scope and profile are live at admission. Do not replace scope,
  activate a different profile, or silently expand to all `Assets` in this task.
- Tools: the five formal ResDB tools only for post-run read-only evidence.

## Admission

Before any command is submitted, capture and verify:

1. The live Unity instance, project path and Unity version.
2. ResDB package and Runtime binding, Service owner and readiness.
3. Current scope, excludes, supported types and active execution profile.
4. Existing active generation, pending requests/claims, worker/staging state and
   available disk/memory information exposed by the product.
5. The exact baseline protection set: project resources and meta files, package and
   lock, runtime pointer, settings/profile, existing active/retained generations and
   prior evidence.

Stale `Library/ResDB` files from different historical epochs are diagnostic context,
not admission proof. A mismatch or first read error stops the attempt before Full.

## One Full Rebuild

After a successful admission, the user starts exactly one normal Full Rebuild. The
run uses a positive finite safety budget selected during admission. The budget is a
stop boundary for safe operation, not a 60-second or 600-second performance gate.
No retry, reconnect, parameter tuning, Recovery, scope/profile change, package
installation, resource edit, Custom Tool, `resdb_automation_v1`, private control-file
write or alternate endpoint is allowed.

Capture the complete existing product evidence: command and claim identity, phase
timestamps, processed/expected counts, coverage, diagnostics, exposed CPU/memory
observations, publication and active-generation receipt, terminal acknowledgement,
worker exit, Service return to idle, locks and staging cleanup. The Service is
resident and must not be stopped merely because Full completed.

## Result classification

`PASS_REAL_FULL_BASELINE` requires all of the following:

- the configured-scope expected set is complete;
- candidate validation and atomic publication succeed;
- the active generation and query binding match the terminal receipt;
- the normal status and one bounded representative query are coherent;
- all owned worker, bridge, lock and temporary state closes normally.

Any first error, cancellation, incomplete coverage, recovery-pending state, stale
binding, orphan row or leaked owned resource is a terminal diagnostic result. Preserve
the first failure and stop. Do not repair or rerun within this task.

## Evidence and limits

Keep the full raw responses and terminal files under a new TASK-351 evidence root.
Compare before/after protection without requiring all normal runtime journals to remain
byte-identical. Report scope size and elapsed time as observed facts. Do not infer
full-project support, performance improvement, freshness continuity, Animation or
AnimatorController support from this one run.

## Authorization

The user authorized one live ZT read-only admission followed by one normal Full
Rebuild. That run completed on 2026-11-17; no additional field run is opened by this
closure. The user performed the Unity clicks; no desktop input or focus takeover
occurred. If a future separately scoped run exposes a Full blocker, repair scope must
be based on that concrete evidence rather than reopening this successful attempt.
