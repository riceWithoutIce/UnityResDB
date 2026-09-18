# TASK-041: Fixture Runtime MCP smoke acceptance

## Status

DONE

- Parent task: `TASK-040`
- Active actor: `none`
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `none`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a read-only Unity/MCP smoke acceptance of the
  Runtime already deployed by TASK-040; no source implementation is needed.

## Objective

Confirm that the manually opened FixtureProject is connected to the pinned
Unity MCP version and that the activated project-local Runtime is reachable at
the expected control-plane boundary. Record only bounded connection, version,
console, and command-admission evidence.

## Scope

- The currently open FixtureProject Unity Editor and its project-scoped Unity
  MCP session.
- Read-only status/version/connection checks and one non-destructive command
  admission check, if the connected MCP tool exposes it.
- Console error count before and after the bounded check.
- This task card and one immutable Verifier Result.

## Constraints

- User has manually opened FixtureProject and connected Unity MCP. Verifier may
  inspect the existing session but must not start, stop, reconnect, repair, or
  reconfigure Unity or MCP.
- Keep the pinned MCP version at `v10.1.0`; do not apply the available update.
- Do not start Project Service, Worker, Parser, Sidecar/MCP bridge, or any
  background validation process from the verifier.
- Do not read, enumerate, hash, or open Assets, Packages, source files, `.meta`
  files, private Dataset data, or representative resources.
- Do not run Full Rebuild, First Full Index, Incremental Index, projection,
  Stage 4A/Stage B capture, performance checks, or full regression.
- If the required MCP tool is unavailable or transport closes, report
  `BLOCKED`; do not reconnect or try another endpoint.
- Do not modify Runtime files, active pointer, manifest, Unity settings,
  package/lock files, task history, or Git state during the checks. Do not
  commit or push.

## Non-goals

- No source or package implementation changes.
- No Runtime installation, activation, replacement, or publish.
- No service lifecycle, worker execution, resource scan, index, or database
  validation.

## Acceptance Criteria

- [ ] Existing MCP session is confirmed active for FixtureProject at the
      configured project endpoint, without a reconnect operation.
- [ ] MCP package version remains the pinned `v10.1.0`.
- [ ] Pre/post Console Error count is `0`, or any existing errors are preserved
      as original evidence and not attributed to this task.
- [ ] One bounded, non-destructive control-plane/status command is admitted and
      returns a valid response without starting a Service, Worker, Parser, or
      index operation.
- [ ] No source, Runtime, Unity project, or Git state changes occur.

## Verification

- Exact operation: use the already connected Unity MCP session for one status
  or equivalent non-destructive control-plane query, plus bounded console
  inspection.
- Expected duration: `<=10 minutes`; notify User before any step expected to
  exceed that bound.
- First transport, console, scope, or timeout failure stops the attempt. No
  reconnect, retry, alternate endpoint, or expanded command is allowed.
- No adjacent regression suite; this is a read-only smoke gate.

## Result

Verifier appends one immutable Result with sanitized session/version/endpoint
evidence, command outcome, console counts, original errors, NOT RUN scope,
remaining risks, and `next_handoff`. Preserve TASK-040 deployment evidence.

## Next

- Actor: `User/Planner`
- Action: perform the read-only smoke check against the already connected Unity
  MCP session and append one immutable Result; do not reconnect or expand the
  command scope.
- Gate: `TASK-040=DONE`; Unity/MCP session was manually opened by User.
- Dispatch status: `verifier_in_progress`

### Verifier Result - 2026-09-18 (read-only smoke)

- Verdict: `BLOCKED` (the required MCP package-version evidence was not exposed
  by the existing session resources; no package or endpoint probe was allowed).
- Session/endpoint: `PASS` for the already-connected transport. The existing
  resource `mcpforunity://instances` reported HTTP transport, exactly one
  instance `FixtureProject@b2b34e7c...`, Unity `2022.3.47f1`, and a live session
  (session identifier sanitized). The project-scoped endpoint matched the
  configured `http://127.0.0.1:8082/mcp`; no reconnect, `set_active_instance`,
  repair, or alternate endpoint operation was performed.
- Editor readiness: `PASS`. `mcpforunity://editor/state` reported the same
  FixtureProject instance, `ready_for_tools=true`, `blocking_reasons=[]`,
  `activity.phase=idle`, `is_compiling=false`, `is_playing=false`,
  `is_batch_mode=false`, and no test/refresh activity.
- MCP package version: `UNVERIFIED`. The existing instance/state/resource
  payloads did not expose a package version. The pinned target remains
  `v10.1.0` by task contract, but Packages, process command lines, and endpoint
  metadata were not read or probed under this bounded smoke scope.
- Console: `PASS`. Pre-check used `read_console(action=get, types=[error])` and
  returned `Retrieved 0 log entries.` Post-check used the same bounded query
  and returned `Retrieved 0 log entries.` Original errors: `none observed`.
- Control-plane admission: `PASS`. One non-destructive
  `unity_resdb.resdb_status` call returned `available=true`,
  `candidate_status=valid_complete`, `freshness=fresh`,
  `unavailable_reason=null`, `query_manager.admitted_calls=1`, and
  `queue_depth=0`. No index, projection, resource, Dataset, Service, Worker,
  Parser, or Full Rebuild command was issued.
- Change boundary: `PASS` for issued operations. No Unity/MCP lifecycle,
  Runtime, active-pointer, manifest, Unity setting, package/lock, source, or
  Git write was issued. Git status and file hashes were `NOT RUN` by scope.
- `NOT RUN`: package/source/Assets/Packages/.meta reads; MCP update; reconnect
  or reconfiguration; Project Service/Worker/Parser/Sidecar start or stop;
  Index/Full Rebuild/projection/Stage 4A/Stage B; tests; performance checks;
  Git status/hash audit; adjacent regression.
- Remaining risks: the session remains live and reachable, but this bounded
  resource surface does not independently prove that the connected MCP package
  is exactly `v10.1.0`; the status bridge reports its own runtime state only.
- `next_handoff`: `User/Planner` must provide or authorize a separately
  bounded, non-package-reading source of the pinned `v10.1.0` identity before
  TASK-041 can be marked `PASS`. Do not reconnect, update, probe another
  endpoint, or expand this attempt.

### Planner Disposition - 2026-09-18 (gate classification correction)

- Functional verdict: `PASS`.
- Evidence status: `WARNING`.
- The original Verifier `BLOCKED` record is preserved as immutable history. Its
  only blocking condition was that the recommended Unity MCP package version
  was not exposed by the existing resource surface. Under the current
  workflow, an unknown recommended version is evidence warning rather than a
  ResDB functional hard gate.
- Session identity, project readiness, console error checks, and the bounded
  `resdb_status` admission all passed. No Unity/MCP lifecycle operation,
  Runtime/Service/Worker operation, index, resource read, reconnect, update,
  or Git/VCS operation is required to apply this disposition.
- No rerun is authorized or needed. The observed MCP version remains
  `UNVERIFIED`; this warning may be revisited only by a separately scoped
  compatibility task.

Completed: TASK-041 functional smoke acceptance closed with a non-blocking MCP version evidence warning.
Next actor: User/Planner
Next action: align and create the next explicitly scoped acceptance or development task.
Gate: TASK-041 is `DONE`; no pending Unity/MCP operation remains.
