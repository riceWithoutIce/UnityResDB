# TASK-056: Representative Dataset capture with integrated route evidence

## Status

DOING

- Parent: `TASK-055`, `TASK-033 Stage B`
- Roadmap capability: new representative Stage 4A Dataset input
- Active actor: `resdb.verifier.deep`
- Active writer: `verifier` (operational evidence only)
- Execution mode: authorized read-only operational capture

## Objective

Perform one fresh, production-sidecar `representative-prepare-manifest`
capture for the reviewed representative project, using the integrated route
evidence capability accepted by TASK-055. Produce a new immutable Dataset and
its same-pass route/settings/binding evidence so TASK-033 Stage B can consume
it later.

The previously published Dataset remains immutable and is never overwritten,
deleted or adopted as a fallback. This task does not run projection, Index or
Full Rebuild.

## Frozen operation

- Project root: supplied out of band by User; do not write the physical path to
  tracked task text or committed evidence.
- Logical root: exactly `Assets`.
- Production exclude: exactly `**/AIWork/**`.
- Entry: exactly `representative-prepare-manifest` through the installed
  production Sidecar/runtime.
- Output: one new, non-existing Dataset directory below the positively owned
  representative report root.
- Read policy: read-only, sequential, at most one active content stream;
  source and `.meta` are never rewritten, normalized, imported or copied.
- Scope: complete source/meta locks plus same-pass sanitized route-admission
  evidence for prefix-dependent YAML candidates.

## Admission and stop rules

Before the capture, perform one bounded Stage A check of runtime identity,
project quiescence, Unity/Sidecar/Service/Worker/Parser/MCP process state,
ownership/lease availability, output containment/non-reparse and memory/disk
headroom. Leave stale non-live descriptors untouched. If admission is not
safe, stop `BLOCKED` without reading resource content.

After admission, invoke the capture exactly once. Target duration is 10
minutes; cooperative hard stop is 60 minutes. Stop immediately on cancellation,
timeout, source or meta drift, reparse/containment violation, ownership/I/O
failure, existing output, malformed evidence or cleanup failure. No retry,
alternate output, partial-result adoption or Full Rebuild is allowed.

## Acceptance evidence

The result must include sanitized, canonical evidence for:

- Dataset manifest, records and capture receipt identity;
- integrated route/settings/profile binding and complete record coverage;
- source/meta lock counts and route bucket counts;
- publication, ownership and cleanup outcome;
- elapsed time and phase telemetry, clearly separated from User/tool wait;
- original error and explicit `NOT RUN` scope.

Do not place physical paths, GUIDs, raw prefixes, private file identities,
private digests or resource content in the task card or console output.

## Forbidden operations

- No second capture, source inventory, retry or alternate scope;
- no Unity project creation, Unity/MCP reconfiguration or background bridge
  restart;
- no Index, projection, Full Rebuild, Runtime deployment or full regression;
- no source mutation, Git stage/commit/push or cleanup of unrelated evidence;
- no AIServer Memory/Wiki query.

## Handoff

- On trustworthy successful capture: hand the immutable evidence to
  User/Planner for a separate read-only verification and TASK-033 Stage B
  decision. Do not start Stage B automatically.
- On failure, cancellation, timeout or blocked admission: append one immutable
  result, preserve the old Dataset and return to User/Planner. Do not retry.

## Next

- Owner: `resdb.verifier.deep`
- Action: run the bounded admission and, if admitted, the one authorized
  capture against the out-of-band project binding.
- Gate: no projection, Index or Full Rebuild in this task.
- Dispatch status: `dispatched`
