# TASK-207: Observer error evidence

## Status

AUTHORIZED / LOCAL IMPLEMENTATION — 2026-11-06. Parent task: TASK-206. User said “ok 继续” after the proposed local-only observer diagnostic correction. TASK-206 live STOP remains immutable; this grant does not resume its connection or unused operations.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; actual unavailable runtime metadata must be disclosed.
- Selection reason: bounded observer diagnostics and focused generated controls, followed by independent stable review.

## Objective

TASK-206 observer retained only repr(FileNotFoundError), losing its filename and traceback. Make the next observer failure attributable to an exact operation/path without weakening first-anomaly STOP. The original missing path and cause cannot be recovered from this new tooling.

## Scope

- New ignored `.codex-artifacts/task207-observer-error-evidence-20261106/`: copy the sealed TASK-206 observer/tools as the starting snapshot; do not edit TASK-206 evidence or its pinned implementation.
- Observer failure diagnostics and directly relevant generated controls, documentation, immutable source/dependency pins and results. This task card may record the final result.
- Reuse existing shared-read and inventory helpers by pinned dependency. No product change or dependency download.

## Constraints and non-goals

- Local only. No real project reads/writes, IPC/MCP connection, Unity/Service access or launch, install, recovery, Full, retry/reconnect, input edit, process kill, Git staging/commit/push, or historical evidence rewrite.
- Keep canonical reads fail-closed on the first error; no retry, cached substitution, tolerated sampling gap or heartbeat/identity/worker/generation gate changes. A future sampling policy needs separate alignment.
- Capture UTC, observer phase, operation, exact attempted path, exception class/message/repr, filename/filename2, errno/winerror when present, cause chain and traceback. Keep the originating error authoritative when notifying the driver fails; report notification failure explicitly. Use the existing resource/evidence ownership rather than a general diagnostics framework.
- File reads and directory enumeration need actionable context, including an enumerated control that moves/disappears before read. Errors writing evidence must not masquerade as target read failures. No need to intentionally exhaust disk or fabricate live evidence.
- Coder sole writer; stable handoff before read-only Verifier. Parent relays results without duplicating review/tests. Do not query AIServer/Wiki.

## Acceptance Criteria

- [ ] New observer failure report identifies operation and exact path, preserves original OS error fields/cause/traceback, and is propagated to protocol operator-stop on normal writable evidence storage.
- [ ] Disappearing canonical mutable record and enumerated request-to-claim move both stop immediately with exact error evidence; no second read or automatic recovery occurs. Real historical path remains unknown.
- [ ] Access/sharing error and a nested inventory failure retain their paths and causes. Failure notifying protocol preserves the initial error and reports the secondary error separately.
- [ ] Existing five TASK-206 generated controls still pass through the new observer entry, retaining raw diagnostic capture, worker cumulative identity and normal owned-process exit behavior.
- [ ] Output remains repo-owned, handles/children are released, old TASK-206 source/evidence hashes unchanged, local implementation/dependencies pinned.

## Gate Classification

- Functional hard gates: incorrect/missing diagnostic identity, weakened stop behavior, direct regression in the named controls or unmanaged owned child.
- Evidence warning: local generated controls do not prove the historical failing path, real OS transient cause, target freshness or live acceptance.
- Functional verdict: pending.
- Evidence status: pending.

## Verification

- Exact command: bundled Python `.codex-artifacts/task207-observer-error-evidence-20261106/tools/controls.py`; use generated repo-only targets and actual observer entry where appropriate. Deterministic injected operation failures are allowed only in a generated fixture adapter, not as a live-mode switch or target retry.
- Expected duration: under 10 minutes per check, under 20 minutes cumulative local development including ordinary fixture/wiring corrections; preserve each failed local result.
- Adjacent regression: copied five TASK-206 observer controls only. No full repository suite or live run.
- Verifier reads stable source/pins and retained complete control evidence; no duplicate rerun required unless a specific evidence contradiction justifies one.

## Ownership

TASK-207 parent owns tools, generated fixtures, reports and pins, retained until explicit task-evidence retirement. Coder owns and joins each fake observer subprocess and closes its pipes/handles on success/failure. Normal and failure evidence is kept under this repository; no external artifact directory is created. Failure releasing an owned resource must name it and the next responsible actor; no unknown-process termination.

## Result

Coder result: local Functional verdict PASS; Evidence status COMPLETE for generated controls, WARNING for real OS/transient behavior and historical reconstruction. Observer SHA-256 `8b8f50f8e12b04ababff932b74b95d396db7c50dad78347ea59e58b47125fa9d`. Five TASK-206 regression controls plus six error controls passed; all owned fake children joined. Independent Verifier verdict: PASS, no blocking finding. Six tool/dependency pins and two TASK-206 source hashes matched. This local PASS cannot resume TASK-206 or establish target freshness.

## Next

- Actor: User/Planner.
- Action: decide whether a new live attempt is warranted. It requires a new explicit grant and evidence root; TASK-206's stopped connection cannot be resumed and unused Full/calls are not inherited.
