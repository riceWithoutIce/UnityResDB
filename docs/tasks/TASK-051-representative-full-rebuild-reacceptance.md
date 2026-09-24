# TASK-051: Representative Full Rebuild reacceptance

## Status

DONE

- Parent task: `TASK-043`, `TASK-048`
- Final actor: `Planner` / `User`
- Final writer: `planner`

## Execution Profiles

- Coder: none
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a single user-triggered production-shaped
  acceptance run after the focused Candidate Build remediation; no source
  implementation is planned.

## Objective

Re-run exactly one real Full Rebuild for the representative ZT Client project
to determine whether the TASK-048 remediation resolves the repeatable memory
failure and reaches the user-facing `<=600s` target.

This task extends the evidence from TASK-043 without overwriting or replacing
its failed historical result.

## Target and scope

- Target project: `F:\work\ZT\Client`
- Existing project-scoped Unity MCP session only.
- One user-confirmed `full_index` / Full Rebuild using the already accepted
  roots and excludes from TASK-043.
- Read-only verification of request, claim, Worker, lifecycle, timing,
  generation/publication, database, Console, memory, and cleanup evidence.

## Acceptance criteria

- [ ] Project identity and Unity/MCP readiness match the target exactly.
- [ ] Exactly one user-triggered Full Rebuild reaches a terminal state without
      duplicate Worker launch or ownership conflict.
- [ ] Coverage, route outcomes, generation/publication digests, database
      integrity, Console delta, and cleanup satisfy the existing contracts.
- [ ] Peak Worker working set is recorded and compared with the active `2 GiB`
      ceiling; the result must include headroom or an explicit failure reason.
- [ ] Non-overlapping phase timings record manifest, source/read, parsing or
      provider, aggregation/write, publication, and cleanup/convergence.
- [ ] The interval from accepted command through publication, active-pointer
      stability, and cleanup is `<=600s` for a performance pass.

## Constraints

- User manually triggers exactly one Full Rebuild; Verifier does not click it.
- Do not run a second Full Rebuild, Incremental, legacy Snapshot Build, retry,
  automatic cancellation, Unity CLI, BatchMode, or alternate MCP endpoint.
- If the run exceeds ten minutes, do not terminate it automatically; continue
  to a bounded terminal result and record `OVER_BUDGET`.
- Do not modify source, Runtime, settings, package/lock files, task history,
  or VCS state during the acceptance run.
- Do not read resources outside the declared roots/excludes or start unrelated
  validation processes.
- A missing Unity/MCP prerequisite is an external `BLOCKED` result, not a
  ResDB implementation failure.

## Verification

- Admission is read-only and must confirm exact target identity, readiness,
  active profile, no stale owner, and empty staging before the user trigger.
- After the one run, Verifier performs one read-only evidence pass. No retry or
  second observation pass is automatic.
- Report correctness and performance separately. A correct but over-budget
  run is `correctness=PASS`, `performance=OVER_BUDGET`, overall `FAIL`.

## Result

Verifier appends one immutable result with command/job/run identity, source
snapshot, coverage, peak memory, phase timings, total elapsed, publication and
database evidence, Console delta, cleanup, original errors, NOT RUN scope,
remaining risk, and `next_handoff`.

### Planner Result - user-cancelled legacy-path run - 2026-09-21

- Functional verdict: `INCONCLUSIVE`. The single authorized run was cancelled
  by the User before candidate completion, validation, publication, or query
  acceptance. No generation was published.
- Evidence status: `COMPLETE` for the bounded cancelled run. The command,
  claim, Worker launch, result, Worker timing, Service timing, lifecycle, ack,
  and measurement receipts close on one source-bound execution. Exactly one
  Worker was launched and the terminal disposition is `cancelled`.
- Performance verdict: `FAIL / OVER_BUDGET`. Command acceptance through
  terminal convergence consumed about `1,964.45s`; Manifest construction
  consumed about `128.82s`; Worker elapsed was about `1,835.21s`, almost all in
  the incomplete `candidate_build` phase.
- The cancelled Worker processed `54,552 / 135,788` Manifest records. Its
  whole-run average was about `29.7 records/s`, effectively unchanged from the
  preceding representative run's approximately `29.1 records/s`. The ten-minute
  target requires at least about `226 records/s` before overhead and roughly
  `300 records/s` after reserving time for Manifest, validation, publication,
  and cleanup.
- The receipt records `46,168` ordinary-YAML attempts, about `3.97 GB` of
  ordinary-provider source reads, `147,741` SQLite transactions/commits,
  `761` backpressure waits, and `7,197` durable heartbeat writes. Aggregate
  operation durations overlap and are not summed as wall time; they identify
  per-resource provider work and high-frequency SQLite publication as the
  dominant diagnostic directions.
- Peak Worker working set was `110,252,032` bytes, well below the active `2 GiB`
  ceiling at cancellation. This proves that the earlier memory failure had not
  reproduced by record `54,552`; it does not prove full-run memory headroom.
- The production process was launched through the legacy `worker` entry, whose
  runtime dispatch remains `IndexWorkerProcess.RunAsync`. It did not invoke the
  internal `FastFullRebuildCoordinator` / `SourceEpochProductionWorkerSession`
  path changed by TASK-048. TASK-031 explicitly left user-facing Fast activation
  outside its completed internal integration scope.
- The known progress-projection defect reproduced: the durable Worker status
  advanced through `building_candidate`, while Project Service and Project
  Control displayed `failed` and `0 / 0`.
- Cancellation converged cleanly: the Worker wrote a canonical cancelled result
  and timing receipts, the lifecycle became terminal, the ack disposition is
  `cancelled`, claim retirement is eligible, and the Worker process exited.
- `NOT RUN`: candidate validation, generation publication, database integrity,
  query acceptance, post-run Console delta, a second Full Rebuild, Runtime
  replacement, or any source/configuration change.
- Remaining risk: the user-facing Full Rebuild still selects the legacy Worker;
  Fast production activation, full-run memory, correctness, and the `<=600s`
  target remain unproven.
- `next_handoff`: owner=`Planner/Coder`; action=`execute TASK-052 as the single
  coherent Fast Full Rebuild production-activation closure`; gate=`do not run
  another representative Full Rebuild through the legacy worker`;
  dispatch_status=`ready_for_task_052`.

## Next

- Actor: `Coder`
- Action: implement TASK-052 so the user-facing Full Rebuild reaches the Fast
  production path without a silent legacy fallback.
- Gate: do not repeat the representative Full Rebuild until TASK-052 source,
  Runtime, control-plane, and focused acceptance gates pass.
- Dispatch status: `ready_for_task_052`
