# TASK-135: Candidate tail observability and owned recovery

## Status

PASS WITH REAL-RUN EVIDENCE PENDING — 2026-10-20; limited independent recheck
closes all four findings and the canonical diagnostics failure.
The original NOT READY snapshot and failed evidence below remain retained.
The User authorized repair of the four independent findings and diagnosis/fix
of the canonical diagnostics failure. No delivery or new Full Rebuild has
occurred, and no representative performance claim is made.

## Execution

- Execution mode: subagent, as explicitly requested by the User.
- Coder: sole implementation writer; returned a stopped NOT READY snapshot.
- Verifier: independent read-only review of reported omissions and existing
  evidence only; no edits, reruns, consumer access, or contact with Coder.
- Native model/reasoning inheritance; no override. Exact runtime settings are
  not independently exposed and are not asserted.

## Objective and approved scope

TASK-134 completed traversal but exceeded cancellation grace during the tail,
without publishing. Improve tail attribution and cancellation evidence, and
recover only the current job's provably owned candidate staging after Worker
exit. Complete both slices before the next real Full Rebuild. The observation
budget remains 1800 seconds and the performance target remains <=600 seconds.

Required behavior: observable finalization, validation, disposal, ownership,
receipt and publication boundaries; cancellation acknowledgement preserving the
interrupted phase; fail-closed cleanup with ownership and safe-exit proof.
No resume, partial publication, historical staging sweep, active-generation
change, resource-body/SQL reads, Unity/MCP launch, commit or push is included.
Preserve all unrelated dirty files and prior evidence.

## Coder result

Changed files under the project-service-poc source directory:

- SourceEpochProductionWorkerSession.cs
- SourceEpochWorkerGate.cs
- FastFullRebuildCoordinator.cs
- FastFullRebuildProduction.cs

These files already contained dirty changes. No pre-edit snapshot was retained;
the Git HEAD diff is not the TASK-135 delta. The current four-file review copy is
`.codex-artifacts/task135-tail-readonly-20261020/source/`, with manifest
`snapshot.json`, SHA-256
`405807c5df39e043680b93826101f15faa0f4cde768f04cdbda0560b88bd93d6`.
This is not a complete build-input manifest.

Coder-reported checks (not rerun by Planner):

- Direct `dotnet build` of `UnityResDB.ProjectService.Poc.csproj --no-restore`:
  initial exit 1 with four compiler errors; corrected build exit 0, zero warnings
  and errors. No persistent-environment evidence supplied for this direct call.
- `Run-Contract-Tests.ps1 -Selector focused-candidate-phase-attribution
  -HardTimeoutSeconds 300`: RunId `20261020T082915878Z`, 2/3, failure.
- `Run-Contract-Tests.ps1 -Selector focused-full-rebuild-failure-attribution
  -HardTimeoutSeconds 300`: RunId `20261020T083136992Z`, reported 15/15 plus
  run-control 10/10.
- `Run-Contract-Tests.ps1 -Selector focused-worker-terminal-convergence
  -HardTimeoutSeconds 300`: RunId `20261020T083316299Z`, reported 6/6.
- Coder did not retain model-visible exit codes for those script calls.
- Coder reported `git diff --check` PASS on changed files.

The failing case is
`phase_production_ordinary_routes_publish_bound_v2_fixed_receipt`:
`CandidateCostDiagnosticsStore.Read: Candidate cost diagnostics are not canonical`.
There is no before-change test baseline. Causation is unknown; the earlier Coder
description of this as an existing fixture issue is withdrawn.

## Known incomplete requirements

1. Cleanup in a generic launcher catch lacks proof that Worker is dead, its lock
   is released, and receipt is absent before deleting current owned staging.
2. `cancellation_ack` replaces the current phase and loses tail attribution.
3. Phase boundaries update memory; only periodic heartbeat persists them.
4. `candidate_validation` starts before writer completion/drain and does not
   identify the actual SQLite validation entrance.

Functional verdict: BLOCKED for delivery. Evidence status: PARTIAL.
Real-process kill/handle release and real Full Rebuild remain NOT RUN.

## Independent limited review — 2026-10-20

NOT READY confirmed. Verifier matched all four source hashes against the review
manifest. No SDK/tests, consumer reads, edits or Coder contact occurred.

- P1: the generic launcher catch can delete staging without proving Worker
  exit. Acquire identity-bound exit evidence and the exclusive lock; recheck
  result, receipt and active generation before ownership-checked deletion.
  Incomplete proof must preserve staging and record the reason.
- P2: cancellation acknowledgement replaces execution phase and maps all such
  failures to publication. Persist acknowledgement/time/observed phase separately.
- P2: boundary notifications only change memory. Use one serialized status writer
  for immediate durable phase changes and periodic heartbeat.
- P2: validation is announced before writer drain. Keep drain in finalization;
  emit validation boundaries at the actual `ValidateCandidate` call in the
  directly related `SingleWriterFactAggregator.cs`.

Verifier found retained `result.json` files under
`.codex-artifacts/unityresdb-validation/evidence/project-service/<RunId>/`.
The temporary `runs` directories had been cleaned by the script. The receipts
confirm 2/3 failure, 15/15 plus 10/10, and 6/6 respectively. All three record the
same source snapshot hash. This confirms the reported results but does not
resolve the canonical failure's cause or replace tests of the new behavior.
Independent logs for the direct build were not obtained.

## Next

Return the consolidated findings to the User for the bounded corrective step:
close the four reported omissions, determine and fix the canonical failure
within the affected boundary, then recheck these findings and direct regression.
No installer or real-run attempt should be started from this snapshot.

## Authorized bounded repair — 2026-10-20

The current Coder snapshot closes the four reported omissions in source and
generated fixtures:

- Generic launcher failure captures the exact launched PID/start/launch identity.
  Recovery accepts only a matching lifecycle launch. Cleanup requires confirmed
  exit of that identity, an exclusive worker-slot lock, a second exit check, and
  rechecks of terminal result, Source Epoch receipt and unchanged active control
  while holding the lock. An active matching generation, any receipt/result,
  unknown exit, busy lock or unproven ownership preserves staging. Only the
  current job's marker-verified candidate is eligible for deletion. A bounded
  `.fast-result.json.cleanup.json` sidecar records the checks and decision;
  unsuccessful diagnostics remain secondary and never replace the terminal.
- Optional status members `cancellation_observed_utc` and
  `cancellation_observed_phase` retain the first acknowledgement independently
  of execution phase. They are omitted when absent, so historical status reads
  retain their canonical shape. Terminal result identities/schemas are unchanged.
- Phase changes, cancellation acknowledgement, periodic heartbeat and terminal
  status use one serialized publisher. A phase change is durably written before
  returning; diagnostic write failure records a secondary status failure without
  replacing the initiating outcome. Per-resource progress stays in-memory until
  the existing heartbeat, avoiding per-resource durable writes.
- Candidate finalization includes catalog enqueue and writer drain. The actual
  SingleWriterFactAggregator validation call emits validation entry and, only
  on return, completion. Disposal/ownership/receipt/publication retain distinct
  boundaries. Stage attribution maps validation to integrity reduction and
  disposal/ownership to cleanup; cancellation does not overwrite that phase.

Canonical diagnostics root cause: factory sizing/idempotence/read-back used
`ExternalControlProtocol.SerializeCanonical` (numeric enum, relaxed escaping),
while the actual writer/strict reader used `IndexWorkerProtocol` (snake-case
string enum, default escaping). `ValidationBreakdown.ResultMode` made their
bytes differ. All candidate-cost byte creation now uses the Worker codec.
Strict canonical assertions remain; Detailed/Summary enum round-trips, actual
byte length, idempotent publication and tampered-byte rejection are covered.
This is an identified cause of the retained failure, not a claim of a passing
pre-change baseline. Historical receipts are not rewritten.

Guarded commands (from repository root):

```powershell
pwsh -NoProfile -File .codex-artifacts/task135-repair-20261020/run-focused.ps1 -Selector focused-full-rebuild-failure-attribution -RunId task135-repair-attribution-01
pwsh -NoProfile -File .codex-artifacts/task135-repair-20261020/run-focused.ps1 -Selector focused-candidate-phase-attribution -RunId task135-repair-canonical-01
```

Both delegate to the existing `Run-Contract-Tests.ps1` with
`-HardTimeoutSeconds 300`. The wrapper and SDK guard force
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` and compare persistent environments.
Both commands exit 0, preserve matching before/after source digests and report
`persistent_environment_unchanged=true`. Each builds and validates real Harness
and Production graphs with zero compiler warnings/errors.

- `task135-repair-attribution-01`: 19/19 failure-attribution fixtures (including
  four new tail fixtures) and 10/10 adjacent run-control fixtures PASS.
- `task135-repair-canonical-01`: 6/6 candidate-phase fixtures and 11/11 adjacent
  candidate-cost fixtures PASS. Generated overhead output is diagnostic only.
- Both bind source snapshot
  `8607d4298c5ecb5c327d4483297269067af19d4d276e47c4aed6acc2eef2c090`.

Retained canonical runner receipts:
`.codex-artifacts/unityresdb-validation/evidence/project-service/<RunId>/result.json`.
Full build/test transcripts, explicit command exit/environment records and
complete source-input manifests:
`.codex-artifacts/task135-repair-20261020/<RunId>/`.
Final changed-file copy/manifest: `.codex-artifacts/task135-repair-20261020/source/`
and `stable-snapshot.json`; this supplements the complete tested input manifest,
and does not replace the original four-file frozen review evidence.

Limits: generated fixtures exercise an owned helper process's confirmed exit,
live process preservation and lock exclusion. A real production Worker killed
inside SQLite, real large-journal handle release and end-to-end Full Rebuild
remain untested. Synchronous SQLite operations still require their existing
cooperative boundaries; cancellation grace and the 1800-second real-run budget
were not extended. No SQL integrity checks were removed, no candidate resume
introduced, and no <=600-second speedup is established by this source repair.

## Corrective authorization — 2026-10-20

The User replied "继续" to the consolidated findings and bounded repair request.
Coder is authorized to close all four findings and diagnose/fix the canonical
diagnostics failure, preserving the initial NOT READY record and failed receipts.
Minimal changes to the directly related aggregator observer boundary, protocol
and focused tests are included where required by those findings. No unrelated
optimization, contract weakening or real-consumer operation is authorized.

Status: CORRECTION IN PROGRESS. Coder remains the sole source writer. Use guarded
SDK tooling with process-only environment settings and retained receipts. Bounded
development compile/wiring/fixture corrections are permitted; preserve failed
results and stop on a semantic conflict, protected-state impact or exhausted
validation allowance. Do not broaden suites. Notify the User if a check exceeds
10 minutes before starting additional checks.

After a stable result, Verifier rechecks only the original findings and adjacent
regression. No delivery, Unity/MCP launch or Full Rebuild occurs in this correction.

## Final limited recheck — 2026-10-20

Functional PASS / Evidence WARNING. All four original findings and the canonical
failure are closed; no remaining repair finding in the bounded review. Verifier
matched the stable manifest, all ten frozen files and all 387 tested input files
to current source. Both guarded command records have exit 0, identical before/
after source digests and unchanged persistent environment. Receipts/transcripts
confirm 19/19 + 10/10 and 6/6 + 11/11, with Harness/Production graph validation.
Explicit warning/error count lines were not retained in those transcripts, so
zero compiler warnings/errors remains Coder-reported, not independently counted.

True Worker termination inside SQLite, large-journal handle release, full
publication and <=600-second performance remain NOT RUN. No synchronous SQLite
cancellation guarantee was added. The limited source review is closed.

Next actor: TASK-136 operator, for the already agreed single delivery/real run.
