# TASK-361: Maintenance state machine POC

## Status

`PASS / VERIFIED / LOCAL_MODEL_ONLY` — 2026-11-17.

- Parent task / authorized stage: TASK-360; user agreed to continue the isolated
  repository state machine POC. TASK-361 was absent from current and all reachable
  historical task paths before creation.

## Execution Profiles

- Execution mode: subagent.
- Coder: `resdb.coder.standard`; Verifier: `resdb.verifier.standard`.
- Reasoning: inherited main session at dispatch; no separate override.
- Actual dispatched model/reasoning metadata: unavailable; do not infer from Profile.
- Selection reason: bounded standalone model, focused deterministic fault tests and
  one stable read-only verification. Coder is the exclusive writer until handoff.

## Objective

Explore the minimum Service-owned parent → Recovery → Full → fresh-verification
policy needed after a background Editor pause, without changing production meaning
or accessing ZT. Prove useful fail-closed behavior with executable fixture traces.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/maintenance-state-machine-poc/`:
  pure Python model, JSON snapshot representation, tests and README.
- This task card and its new local evidence directory.
- Protected/non-goals: ZT and all real Unity projects/processes; Service startup;
  installed/dist packages, runtime, formal wire protocols, Editor/Service production
  code and config; existing dirty work and historical evidence.
- Resources: in-memory model objects belong to each short test process and die at
  process exit. No listeners, workers, locks, callbacks or actual command files.
  New source and evidence are retained for review under this task; no automatic deletion.

## Authorization envelope

- Source: the user's agreement/continuation of the repository-only isolated POC
  described by the parent handoff; no real Unity/Service/Full/Recovery effects.
- Permitted effects: local implementation, debugging, meaningful focused tests,
  task documentation and independently recorded evidence.
- New external effects/decisions: none. No front-end input or focus operation.
- Autonomous work: ordinary implementation/test corrections and in-scope findings.
- Missing decisive information/user interaction: none for this model.
- Escalation: real integration, product contract changes or protected state effects.
- Live attempts: none; historical one-Full grants remain consumed and unchanged.

## Constraints

- Scope hard limit: no ZT connection, Unity operations, real Service or command I/O.
- Correctness: no replay after unknown submission; one Recovery/Full per attempt;
  no false fresh from publication/old applied; finite nonrefundable modeled budget;
  no hidden query side effects; disable is not cancellation.
- Adjustable plan: standard-library Python, explicit fixture parameters, deterministic
  elapsed-time input and conservative active-restart UNKNOWN.
- No production persistence or safety-gate proof is claimed from fixture inputs.

## Non-goals

Real adapters, atomic filesystem transactions, actual clock/downtime accounting,
untrusted protocol codec, worker cancellation, paired distribution, installation,
runtime performance or field acceptance. No change to the existing five-second
continuity rule or existing fresh/stored contract.

## Acceptance Criteria

- [x] Gap → at most one Recovery, new epochs → at most one Full → separately bound
  fresh proof; baseline_required skips Recovery and fresh performs no work.
- [x] All busy/unknown gates and insufficient stability prevent child creation.
- [x] Crash at parent/intent/submission/Recovery-finished/publication stages cannot
  create another child; budgets/episode accounting survive JSON restoration.
- [x] Disable/pause preserve submitted work but prevent new children; late publication
  remains recorded after a budget/owner stop without upgrading to fresh.
- [x] Duplicate/old episode, binding/owner changes, failed/unknown/late/out-of-order
  results stop or coalesce with no replay; new episodes require successful prior work.
- [x] Strict fresh rejects stale/old applied and queries do not mutate the model.
- [x] Required focused test suite passes; remaining production limits are explicit.
- [x] Stable read-only Verifier verdict consolidated by Planner.

## Gate Classification

- Functional hard gates: the model acceptance criteria above and focused test pass.
- External prerequisites: none for fixture validation; no live operation is admitted.
- Warnings: manually injected evidence/time and trusted snapshot are not a production
  authorization, transaction, receipt/fence, Editor readiness or freshness proof.
- Coder functional verdict: `PASS`; evidence status: `COMPLETE_FOR_MODEL`.

## Verification

```powershell
# workdir: Packages/com.rice.unity-resdb/Tools~/maintenance-state-machine-poc
python -B -m unittest -v test_maintenance
```

Python 3.13.0a6 already installed; no dependencies/downloads/SDK were added. Test
process duration was approximately two seconds including launch; suite 0.009s.
No adjacent/full repository suite is relevant because the isolated module has no
production references. `-B` avoids creating source-directory pycache.

## Result

Coder implemented `maintenance.py`, `test_maintenance.py`, README and this task card.
28 tests pass, including table-driven gate/binding/crash cases. Initial self-check
had one failure: a repeated notification for the original gap during Recovery
submission incorrectly became `gap_during_attempt`. Corrected the old-gap phases
to coalesce while Recovery is in flight; the same test now passes. New gap after
Recovery still stops. No failed result was relabeled as a pass.

Snapshot restoration conservatively marks every active parent UNKNOWN; it does not
prove exactly-once durable execution. All fixture timing values are explicitly
test-only. Real adapters, persistence, locks, time/downtime accounting and genuine
gate/receipt evidence remain outside this result. No protected files, live processes,
formal protocol or installed package were modified; no foreground takeover occurred.

Evidence: [Coder Result](../../.codex-artifacts/task361-maintenance-state-machine-poc-20261117-175037/Result.md).

### Stable read-only verification

Verifier verdict: `PASS_LOCAL_MODEL_ONLY`, no substantive finding against the eight
bounded model oracles. Frozen implementation, tests and README hashes matched;
28 tests independently passed (evidence-captured run 0.012s, exit 0). Actual model
metadata was unavailable; dispatch/reasoning inherited with no override. Verifier
only wrote its own new evidence directory. The first hash-list generation included
its own open CSV and failed; an explicit file list corrected the evidence command,
without source changes or effect on the test result.

Two conservative limits remain explicit: all active restored parents stay UNKNOWN;
and a direct-baseline success followed by a gap in the same continuity stops under
the model's new-continuity rule. This does not prove all later background pauses
can recover automatically. Production submission reconciliation, real time and
downtime accounting, genuine busy/receipt/fence evidence and cancellation remain
integration work, not acceptance obtained from the model.

Evidence: [Verifier Result](../../.codex-artifacts/task361-verifier-20261117-175457/Result.md).

## Next

- This isolated implementation and focused verification slice is complete.
- A later integration slice should first resolve the documented restart and episode
  restrictions and specify durable submission, actual lifecycle gates and budget
  accounting. This completion does not start production integration or a field run.
