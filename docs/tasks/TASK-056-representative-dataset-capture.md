# TASK-056: Representative Dataset capture with integrated route evidence

## Status

BLOCKED

- Parent: `TASK-055`, `TASK-033 Stage B`
- Roadmap capability: new representative Stage 4A Dataset input
- Active actor: `User/Planner`
- Active writer: `none`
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

- Owner: `User/Planner`
- Action: decide whether to authorize a separate production Runtime
  installation/activation containing the accepted TASK-055 implementation,
  then issue a new bounded admission and capture authorization.
- Gate: no projection, Index or Full Rebuild in this task.
- Dispatch status: `blocked_awaiting_runtime_activation`

## Verifier Operational Result - Stage A - 2026-09-24

- Verdict: `BLOCKED` at installed Runtime identity admission. The one authorized
  `representative-prepare-manifest` invocation was **not** dispatched or consumed.
- Selected project: the User's out-of-band binding was used locally only. The
  proposed logical root remained `Assets` and the production exclude remained
  `**/AIWork/**`; neither was enumerated or read.
- Runtime check: the active pointer and its selected manifest have matching
  digests, but the selected installed production Project Service assembly is
  the earlier distribution and contains neither the integrated route-evidence
  type nor the integrated Dataset route-binding schema required by TASK-055.
  It cannot establish the frozen TASK-056 same-pass binding. No alternate
  executable, Runtime publication, activation, repair, or retry was attempted.
- Partial Stage A observations: the selected project root and private report
  boundary existed and the inspected ancestor chain had no reparse point. No
  matching selected-project Unity, ResDB Sidecar, or Unity MCP process was
  observed. Other projects' live processes were left untouched. Available
  physical memory was approximately `6.28 GiB`; free output-volume space was
  approximately `117.36 GiB`. The remaining ownership, lease, staging, and
  proposed new-output admission checks were not continued after the first
  blocking Runtime result; no quiescence or capacity PASS is claimed.
- Publication and cleanup: no new capture directory, Dataset manifest/records,
  capture receipt, route/settings/binding pair, or owned staging was created.
  The previously published Dataset and protected local state were untouched;
  cleanup was not applicable.
- Timing: Stage A was bounded; an independent admission wall timer was not
  recorded. Capture elapsed time, phase telemetry, the 10-minute target, and
  the 60-minute cooperative stop are `NOT RUN` / not applicable because the
  capture never started. User/tool wait is not included as capture time.
- Original error: no command or OS error occurred. Stable blocker:
  `installed_runtime_missing_integrated_dataset_route_evidence`.
- `NOT RUN`: source/meta inventory or content/hash reads; the single Sidecar
  capture; Dataset/route/settings binding verification; ownership/lease and
  staging admission checks after the blocker; projection; TASK-033 Stage B;
  Index; Full Rebuild; Runtime deployment; Unity/Unity MCP lifecycle;
  full regression; AIServer Memory/Wiki; Git stage/commit/push.
- Remaining risk: TASK-055 source-level acceptance is not evidence that this
  project's active installed Runtime contains that implementation. Operational
  Dataset capture and performance remain unverified.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a
  separate installation/activation of a production Runtime containing the
  accepted TASK-055 implementation, then issue a new bounded admission and
  capture authorization`; dispatch_status=`blocked_awaiting_user_planner`.

## Planner Handoff - Stage A runtime blocker - 2026-09-24

- TASK-056 is `BLOCKED` before capture. The active pointer/manifest identity
  matched, but the selected installed production Project Service assembly is an
  earlier Runtime distribution and lacks TASK-055 integrated route-evidence
  implementation and schema.
- No source or `.meta` content was read; no output, Dataset, receipt, route
  pair, staging or cleanup was created. The old Dataset and protected state are
  unchanged. Ownership/lease checks after the first blocker, capture timing,
  Unity/MCP lifecycle and all downstream gates are `NOT RUN`.
- Next actor: `User/Planner`. Next action: authorize a separate supported
  production Runtime installation/activation containing accepted TASK-055 code;
  after activation, create a fresh bounded TASK-056 admission/capture attempt.
  Do not retry the capture against the old Runtime.

## Planner Update - TASK-057 Runtime activated - 2026-09-24

- TASK-057 completed with `PASS`: the active project-local Runtime now contains
  the accepted TASK-055 integrated route-evidence implementation, and its
  pointer/manifest binding passed read-only verification. The prior Runtime
  remains retained.
- TASK-056 remains a new attempt boundary. The earlier blocked Stage A result
  is immutable; no capture was consumed. Next action is a fresh bounded Stage A
  admission against the newly activated Runtime, followed by the one capture
  only if that admission passes and the exact operation is still authorized.
