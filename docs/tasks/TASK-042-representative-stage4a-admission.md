# TASK-042: Representative Stage 4A admission

## Status

DOING

- Parent task: `none`
- Active actor: `resdb.verifier.standard`
- Active writer: `none`

## Execution Profiles

- Execution mode: subagent
- Coder: none
- Verifier: resdb.verifier.standard
- Selection reason: bounded read-only admission against an already opened
  representative Unity project; no source implementation is required.

## Objective

Confirm that the representative ZT Client Unity project is admitted for a
future Stage 4A Dataset Manifest capture without reading representative
resources or starting any indexing or projection operation.

Target project supplied by User: `F:\work\ZT\Client`

## Scope

- The already opened ZT Client Unity Editor and its existing project-scoped
  Unity MCP session.
- Read-only project identity, editor readiness, Console baseline, ResDB
  Runtime reachability, and Project Control status.
- Read-only Service/Worker admission state, locks, staging state, and bounded
  output-capacity observations exposed by the existing control plane.
- Confirmation of the proposed Stage 4A roots, excludes, output boundary, and
  hard time budget without enumerating the resource tree.
- One immutable Verifier Result with functional and evidence status.

## Constraints

- User has opened the target Unity project and connected its Unity MCP. The
  Verifier may inspect that existing session but must not start, stop,
  reconnect, repair, reconfigure, or probe another Unity/MCP endpoint.
- Unity MCP version is advisory. An unknown or different recommended version
  is a warning unless an observed incompatibility prevents a required control
  plane operation.
- Do not use Unity CLI, BatchMode, a second Unity instance, or any locally
  launched validation process in this Stage A admission.
- Do not enumerate, open, read, hash, or parse Assets, Packages, source files,
  `.meta` files, private Dataset data, or representative resources.
- Do not execute Dataset Manifest capture, Stage 4A capture, Full Rebuild,
  First Full Index, Incremental Index, projection, performance checks, or full
  regression.
- Do not start Project Service, Worker, Parser, Sidecar, or background
  validation processes. Do not clear leases, remove locks, or clean staging.
- If the existing MCP session is unavailable, disconnected, or cannot identify
  the target project, stop and report an external-prerequisite block. Do not
  switch to Unity CLI or another endpoint.
- Do not modify Runtime files, active pointers, manifests, Unity settings,
  package/lock files, task history, or repository state. Do not perform any
  Git, SVN, or other version-control operation.
- The proposed Stage 4A roots/excludes are admission inputs only. The initial
  proposal is roots=`Assets` and excludes=`**/AIWork/**`; do not validate it by
  reading the resource tree in this task.
- The proposed capture hard limit is 60 minutes. This is a future execution
  budget, not a Stage A performance result.

## Non-goals

- No source or package implementation changes.
- No resource enumeration, source/meta hashing, Dataset Manifest capture, or
  Full Rebuild.
- No Runtime installation, activation, replacement, or publish.
- No service lifecycle, worker execution, index, projection, or database
  validation.
- No Unity MCP upgrade or version compatibility audit.

## Acceptance Criteria

- [ ] The existing MCP session identifies the target ZT Client project and the
      Editor is ready for bounded read-only tools.
- [ ] Console Error baseline and post-check are captured; new task-attributed
      errors fail the functional gate, while pre-existing errors remain
      baseline evidence.
- [ ] ResDB Runtime and Project Control status are reachable without starting
      Service, Worker, Parser, Sidecar, index, or projection work.
- [ ] Service/Worker admission state is idle and no active task, lock, or
      staging condition prevents a future Stage 4A capture; stale non-live
      metadata is recorded, not repaired.
- [ ] The proposed roots, excludes, output boundary, and 60-minute future
      budget are recorded as unexecuted admission inputs.
- [ ] No resource tree, private Dataset, source, `.meta`, Runtime, Unity
      setting, or repository state is changed or read outside this scope.

## Gate Classification

- Functional hard gates: target-project identity, editor readiness, ResDB
  control-plane reachability, unexpected task-attributed Console Errors,
  active conflicting Service/Worker ownership, or unauthorized state changes.
- External prerequisites and scope: an unavailable or mismatched existing MCP
  session blocks this Unity-scoped task only; it does not indicate a ResDB
  implementation failure.
- Evidence or operational warnings: unknown MCP package version, stale
  non-live owner metadata, unavailable optional capacity telemetry, and all
  unexecuted Stage 4A capture inputs.
- Functional verdict: `PASS | FAIL | BLOCKED`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact operation: use the already connected ZT Client Unity MCP session for
  bounded project/editor, Console, Runtime, Project Control, and admission
  status queries only.
- Expected duration: `<= 10 minutes`; if exceeded, notify the User and stop
  the current attempt.
- Adjacent regression suite: `none`.
- In-scope run budget: one read-only admission attempt; first transport,
  scope, ownership, or timeout failure stops the attempt. No retry or fallback
  to Unity CLI is allowed.
- Do not request a full regression by default.

## Result

Verifier appends one immutable Result containing sanitized session/project
identity, readiness, Console counts, Runtime/Project Control state, admission
observations, unexecuted Stage 4A inputs, original errors, NOT RUN scope,
functional verdict, evidence status, remaining risks, and `next_handoff`.
Preserve TASK-040 and TASK-041 history. This task does not authorize Stage 4A
capture or any resource read.

### Verifier Result - Attempt 1 (2026-09-18)

- Functional verdict: `BLOCKED`.
- Evidence status: `PARTIAL`.
- The only exposed ResDB control-plane call, `resdb_status`, returned the
  original error `query_unavailable: The project Query Manager is unavailable.`
- The target project identity and Editor readiness were not confirmed; Console,
  Runtime, Project Control, Service/Worker ownership, locks, staging, and
  capacity checks were not run after the first required query failed.
- No retry, fallback, Unity CLI/BatchMode, endpoint switch, process lifecycle
  action, resource read, capture, index, projection, rebuild, or VCS operation
  occurred. No files or evidence were modified by the Verifier.
- Unexecuted admission inputs remain roots=`Assets`,
  excludes=`**/AIWork/**`, and future hard budget=60 minutes.
- `next_handoff`: User/Planner must restore the existing target session's
  Query Manager before a fresh bounded attempt; this Attempt 1 is immutable.

### Planner Authorization - Attempt 2 (2026-09-18)

- Scope is limited to one fresh read-only admission attempt against the same
  already connected ZT Client Unity MCP bridge.
- The user-provided Puerts MCP configuration screenshot is context only; it
  does not authorize switching to `127.0.0.1:19011/mcp` or probing another
  endpoint.
- Attempt 2 may issue the same initial `resdb_status` query once. If Query
  Manager remains unavailable, stop immediately and return `BLOCKED` without
  retry, fallback, reconnect, or expanded checks.
- No Unity CLI, BatchMode, process lifecycle, resource read, capture, index,
  projection, Full Rebuild, or VCS operation is authorized.

## Next

- Actor: Verifier
- Action: Perform Attempt 2's single bounded read-only admission attempt
  against the same already connected ZT Client Unity MCP session.
- Gate: User has opened the target Unity/MCP session; no Unity CLI fallback.
- Dispatch status: `verifier_in_progress`
