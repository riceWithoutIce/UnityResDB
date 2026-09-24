# TASK-040: Deploy Runtime to FixtureProject

## Status

DONE

- Parent task: `TASK-039`
- Active actor: `User/Planner`
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `none`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a bounded operational deployment and read-only
  acceptance of an already verified Runtime; no source implementation is
  authorized.

## Objective

Install and activate the TASK-039 verified production Runtime in the selected
`FixtureProject` through the package-owned supported publication path, then
verify the generated Runtime boundary. This task prepares the FixtureProject
for a later, separately authorized runtime command or Fixture gate.

## Scope

- The package-owned Runtime publication path and the selected FixtureProject's
  generated `Library/ResDB` ownership tree only.
- One supported self-contained `win-x64` publish/install/activation operation.
- Read-only verification of the active pointer, Runtime manifest, published
  files, production dependency boundary, and command/help surface.
- This task card and an immutable Verifier Result.

## Constraints

- The FixtureProject physical path is an operational input and must not be
  written into tracked task results, commits, or public summaries.
- User must confirm the Unity Editor and the selected project are closed before
  any publication command. Planner must not close Unity or terminate any
  process automatically.
- Before publication, perform one bounded process/lease check. If a matching
  Unity, Runtime, Project Service, Worker, or MCP bridge process/lease remains,
  stop and report `BLOCKED`.
- Invoke the package-owned supported publisher exactly once. Do not manually
  copy, edit, repair, or replace Runtime files; do not use an alternate feed or
  flavor; do not retry after failure.
- Publication may recreate the fixed generated Runtime directory and atomically
  replace `active-runtime.json`; this is the only intended external write.
- Do not launch Unity, Unity MCP, BatchMode, Project Service, Worker, Parser,
  MCP bridge, source scan, Dataset read, Index, or Full Rebuild.
- If Unity MCP is unavailable, notify the User; do not reconnect, repair, or
  reconfigure it.
- Do not query AIServer Memory/Wiki, inspect consumer projects, run full
  regression, stage, commit, push, or modify unrelated dirty/protected state.

## Non-goals

- No source or package implementation changes.
- No consumer project integration beyond this FixtureProject deployment.
- No runtime command execution that starts a Service/Worker or reads resources.
- No representative project, private Dataset, Stage 4A/Stage B, projection,
  Index, or performance validation.

## Human Gates

### Gate A: Closed Project

- User confirms FixtureProject is closed.
- Planner performs one bounded process/lease check and records PASS or BLOCKED.

### Gate B: Publish And Activate Once

- After Gate A passes, run the supported package publisher once with the
  explicitly selected FixtureProject root and activation enabled.
- On any failure, preserve the original error and stop. Do not retry or repair
  the active pointer in the same attempt.

### Gate C: Read-Only Deployment Verification

- Verify active pointer schema, package version, RID, containment, selected
  Runtime directory, manifest name, and manifest SHA-256.
- Verify every manifest file path, length, and SHA-256; exactly one production
  Sidecar entry point; required ProjectService/StableReader/Provider/
  Aggregator production assemblies; zero Harness artifacts or deps references.
- Verify runtime config/framework, native SQLite identity, licenses, and the
  existing distribution checks.
- Verify no matching Runtime/Service/Worker/bridge process remains after the
  bounded checks.

## Acceptance Criteria

- [ ] Gate A passes with the project closed and no matching live process/lease.
- [ ] Gate B completes exactly once through the supported publisher with an
      active pointer selecting the newly published Runtime.
- [ ] Gate C passes all active pointer, manifest, dependency-boundary, and
      production command/help checks without starting a Service or Worker.
- [ ] No Unity, MCP, source, Dataset, Index, or Full Rebuild operation runs.

## Verification

- Exact operation: one package-owned publish/install/activate command after
  User confirmation of Gate A; then the bounded read-only checks in Gate C.
- Expected duration: `<=10 minutes`; notify User before any step expected to
  exceed that bound.
- First failure stops the attempt. No retry, alternate runtime, manual copy,
  pointer repair, or cleanup outside the publisher-owned tree.
- This is a deployment-only task; no Coder stage or source build is required.

## Result

Verifier appends one immutable Result with Gate A/B/C outcomes, sanitized
Runtime/manifest identity, changed generated paths, original error, cleanup,
NOT RUN scope, remaining risks, and `next_handoff`. Preserve all prior
TASK-039 results; do not rewrite their historical evidence.

## Next

- Actor: `User/Planner`
- Action: record the completed FixtureProject Runtime deployment and Gate C
  acceptance. Any Unity/MCP or Runtime command execution requires a separate
  task and explicit authorization.
- Gate: `TASK-039=DONE`; Gate A and Gate B have passed.
- Dispatch status: `closed_gate_c_pass`

### Gate A Preflight - 2026-09-18

- User confirmed the FixtureProject was closed.
- One bounded process attribution check found three live processes still bound
  to the selected FixtureProject. No process was terminated and no
  Runtime/lease/pointer was modified.
- Gate A result: `BLOCKED`.
- Next action: User must close or stop the target-bound processes, then provide
  a new explicit Gate A confirmation. Do not run Gate B from this state.

### Gate A Process Clearance - 2026-09-18

- User explicitly authorized termination of the three target-bound Sidecar
  processes identified by the preceding attribution check.
- Exactly those three processes were terminated; a same-scope follow-up found
  zero remaining FixtureProject-bound Sidecar processes.
- No Unity Editor, unrelated process, Runtime file, lease, or active pointer
  was modified.
- Gate A process condition: `PASS`.
- Next action: User must confirm whether to start the read-only Gate C review.

### Gate B Result - 2026-09-18

- Gate A was reconfirmed by User and the package-owned publisher ran exactly
  once for the selected FixtureProject.
- Locked restore, self-contained `win-x64` publish, distribution verification,
  manifest generation, launcher installation, and atomic active-runtime pointer
  publication all completed successfully.
- Native SQLite verification reported version `3.53.3`; the published Runtime
  was not started and no Service, Worker, Unity, or MCP bridge was launched.
- No source, package, Dataset, Index, Full Rebuild, or Git operation was
  performed. No retry or manual Runtime copy/repair was used.
- Gate B result: `PASS`.
- Next action: User must confirm whether to start the read-only Gate C
  Verifier review. Do not open Unity or run a Runtime command before that
  review is complete.

### Gate C Verifier Result - 2026-09-18

- Verdict: `BLOCKED`.
- Gate C artifact checks passed: active pointer and manifest bindings were
  canonical; all 244 manifest entries matched contained files, lengths, and
  SHA-256 values; the single production Sidecar entry point, runtimeconfig,
  production dependencies, licenses, native SQLite `3.53.3`, and the existing
  distribution verifier all passed. Help exposed only the three representative
  commands and no focused command.
- Process-cleanliness gate failed: one target-bound `UnityResDB.Sidecar.exe`
  remained and was classified as an MCP bridge. A stale `service-owner.json`
  still reported `leaseState=active` without matching the live process.
- No process was terminated and no Runtime, pointer, lease, task card,
  evidence, or Git state was modified by Verifier. No Unity, Service, Worker,
  Parser, MCP bridge, Dataset, Index, or Full Rebuild operation was started.
- `next_handoff`: User/Planner must authorize the operational stop/close of the
  target MCP bridge and handling of the stale owner/lease, then request one
  bounded process/lease recheck. Do not rerun Publish or modify Runtime files.

### Gate C Process Clearance - 2026-09-18

- User authorized the operational clearance after the Gate C blocked verdict.
- The one target-bound MCP bridge process was stopped. The stale owner
  descriptor was atomically marked `stopped`; the existing zero-byte lock was
  retained and confirmed openable, with no active holder.
- Bounded recheck: target-bound Sidecar processes `0`, owner state `stopped`,
  lock openable `true`; result `PASS`.
- Runtime files, active pointer, manifest, source, prior evidence, and Git state
  were not otherwise modified; this task card records the clearance. Unity,
  Service, Worker, Parser, MCP bridge,
  Dataset, Index, and Full Rebuild remained not started.
- Gate C final result: `PASS`; TASK-040 is complete.
