# TASK-243: Recovery evidence phase sequence repair

## Status

DONE

- Parent task / authorized stage: TASK-242 follow-up offline tooling repair; TASK-242 live attempt remains stopped.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at each role's dispatch
- Selection reason: repeated cross-component recovery phase failures require behavioral validation and independent stable-result review. Registered model: gpt-6.1-sol for both roles.

## Objective

Repair and exercise the complete local evidence-tool sequence: sealed protocol phase 1 and PASS, explicit observer Recovery arming/readiness, request and new epochs, valid recovery collector receipt and protocol phase 2, explicit Full arming/readiness, publication and protocol phase 3. Eliminate the wrong-directory/late fallback introduced in TASK-241 without weakening epoch, authority, receipt or STOP checks. Provide a usable caller entry that prevents requesting user action before observer readiness or after expiry/STOP.

## Scope

- Primary implementation: new `.codex-artifacts/task243-recovery-phase-sequence/` candidate, orchestration/arming entry, behavioral fixtures, results and source pins; this card.
- Necessary read-only inputs: TASK-242 prepare_core.py/prepare242.py; TASK-241 diagnostic_observer.py; TASK-239 publication_lock.py/evidence_guard.py; TASK-217 driver.py, pinned_parser.py, collector and native shared-reader tools; TASK-219 phase-2 proof derivation.
- Preserve historical sources, stopped attempts and receipts. Derived successor files must remain separately owned and pinned. Include directly needed wiring dependencies; avoid a general orchestration framework or product redesign.
- Product source, Unity projects/processes, installed runtime, live controls, published generations, user inputs and unrelated dirty state are protected.

## Authorization envelope

- Source: user accepted the proposed offline full-sequence repair and said "好的继续".
- Permitted effects: local implementation, synthetic fixture I/O and owned fake processes if needed; self-checks, debugging, direct dependency fixes and independent review.
- New effects: none. This continuation does not authorize another live attempt, connection, target read/write, Unity action, install or Full. Historical single-attempt limits persist.
- Autonomous work: normal technical choices, bounded local iterations and in-scope finding repair/recheck.
- Necessary user interaction: none for this offline slice.
- Escalation: only missing decisive information or materially expanded effects/contract/protected state.
- Live attempts: none in this task; never resume TASK-242.

## Constraints

- Keep existing producer queue-lock capture, 250ms bound, five-second product rule and narrow diagnostic read allowlist intact. Do not add producer errors to allowed gaps or turn diagnostic gaps into freshness PASS.
- Recovery permission, observer readiness, recovery result and Full permission are separate facts. Protocol phase-1 presence alone is not permission to accept an epoch change. Full requires the actual recovered epoch and valid receipt/protocol prerequisites.
- Use the actual derived Monitor.tick/run and actual arming/caller entry under the real three-directory fixture layout. A copied state-machine model, boolean helper alone, AST/string check or compilation alone is insufficient.
- A single Coder owns writes; parent does not inspect changing implementation. Verifier is read-only on a stable snapshot. No live Unity/MCP/AIServer access or real-target tooling invocation.
- Owned fixture artifacts remain referenced by this card/results for regression reuse; repository maintainer owns retirement when superseded. Fake processes, threads and handles must close on success/failure/cancel; incomplete cleanup is explicit and actionable.

## Non-goals

- Historical evidence rewrite, contention-cause proof, production freshness/performance acceptance, product-policy changes and real installation.

## Acceptance Criteria

- [x] Valid behavioral path exercises real observer and caller through Recovery then Full with exact directories and proof bindings; successor transitive tool/source pins are retained.
- [x] Before observer Recovery readiness, requests/new epochs fail closed. Arming requires sealed phase-1/PASS prerequisites; a prompt cannot become ready merely from a gate file or stale latest receipt.
- [x] Missing/malformed/foreign/wrong-path gates, invalid receipt, premature Full, inconsistent epoch, duplicate action and STOP/expiry cases are rejected by the relevant actual entry points.
- [x] User-wait/deadline simulation makes action readiness false after STOP/expiry and preserves terminal failure. Document the parent duty to stay active and immediately notify STOP; do not claim software can revoke an already-visible user prompt.
- [x] Product read/epoch/gap guarantees remain unchanged; historical attempts are untouched; owned local live resources close.
- [x] Stable Coder evidence receives independent read-only focused verification. Findings are repaired and rechecked autonomously within this scope.

## Gate Classification

- Functional hard gates: real phase ordering, authority/proof identity, fail-closed STOP/deadline behavior and fixture behavioral checks.
- External prerequisites: none; no target access.
- Evidence warnings: synthetic validation does not establish live Recovery, publication contention elimination or freshness.
- Functional verdict: PASS
- Evidence status: COMPLETE (offline task only)

## Verification

- Coder supplies exact offline commands and retained full outputs, including meaningful positive and adversarial controls against actual entry points; compilation is supplemental.
- Local iterations are proportional and AI-managed; preserve initiating failures and report meaningful delays. No arbitrary local run-count gate.
- Focus review on original phase/wiring failures and directly affected regression risk; do not expand into unrelated audit.

## Result

Coder Result and independent Verifier Verdict below complete this offline task.

## Next

- Actor: Planner / User
- Action: offline repair complete. Any subsequent live attempt must have its own applicable authority and fresh budget; TASK-242 remains stopped. No Unity action is requested by this result.

## Coder Result — stable review admission

- Profile `resdb.coder.deep`; registered model `gpt-6.1-sol` per dispatch. Native
  model ID/numeric reasoning metadata are unavailable to this role; no override
  was supplied, and main-session reasoning was inherited.
- Offline successor: `.codex-artifacts/task243-recovery-phase-sequence/`.
  Explicit Recovery/Full arming precedes epoch checks and requires sealed
  protocol/PASS bindings; first matching successful observer tick establishes
  readiness. Full binds actual recovered epoch/command, retained validated
  collector receipt/history and phase-2 proof. Actual caller arm/wait/check/finish
  entries bound user waits, stale readiness, STOP, expiry and duplicate actions.
- Actual behavioral command:
  `python .codex-artifacts/task243-recovery-phase-sequence/behavioral_controls.py`
  exited 0, **PASS 45/45**. Full canonical results:
  `.codex-artifacts/task243-recovery-phase-sequence/fixtures/1794147513612014800/result.json`;
  output `validation-stdout.txt`, command receipt `validation.json`.
  Actual observer tick/run, caller CLI/class, native synthetic reads/queue lock,
  actual collector and actual four-call fake driver were exercised. Compilation
  via `python -m compileall -q .codex-artifacts/task243-recovery-phase-sequence`
  also exited 0 (supplemental).
- Scope includes copied/transitively pinned collector/parser/publication helpers,
  templates and the driver's direct ownership cleanup fix. Original fake child
  handles close on success, timeout, cancellation and forced stubborn-child exit;
  owned thread/tasks join. No unresolved cleanup failures. Three initiating
  fixture-only failures are retained and explained in `result.md`.
- Source pins `tool-pins.json`; stable manifest `stable-coder-snapshot.json`;
  complete implementation/evidence/ownership/usage details in `result.md` and
  `README.md`. Observer SHA-256:
  `85863161e2b83114db0960885b6557da769d6c9c9913bdc3c77694d02c0995ce`;
  caller SHA-256:
  `e760995201c88abde7b0b2dde5a77403ba1d2c2e76455b96c90069b83694a95a`.
- No protected product source, historical attempt/receipt, external target,
  Unity, MCP or real target process was touched. Existing unrelated dirty state
  remains preserved. TASK-242 remains stopped. This is synthetic local tool
  sequence evidence only, with no live/freshness/contention/performance/release
  claim. Parent must remain active through a future authorized user wait and
  immediately notify STOP; software cannot revoke an already visible prompt.
- Retained artifacts are repository-maintainer-owned regression evidence until
  superseded. Coder writes are frozen; independent read-only Verifier is next.

Final controls output-option check: **PASS 45/45** at
`.codex-artifacts/task243-recovery-phase-sequence/verifier-runs/coder-output-option-check/result.json`.
Verifier may pass `--output-root` with a new successor `verifier-runs/<unique>`
root to preserve all existing evidence and stable pointers.

## Independent Verifier Verdict

**PASS. No actionable findings.** Profile `resdb.verifier.deep`, registered model
`gpt-6.1-sol`; reasoning inherited without override. Actual runtime model ID and
numeric reasoning metadata were unavailable to the role.

- Stable manifest SHA-256 matches
  `f5fbdcdd8dea7e8582c1260ad268a563ea683a94ffb9f2eee27173d1b9a6dc2b`.
  All 1,559 entries and 21 candidate / 23 historical-input tool pins matched.
- Independent command:
  `python .codex-artifacts/task243-recovery-phase-sequence/behavioral_controls.py --output-root .codex-artifacts/task243-recovery-phase-sequence/verifier-runs/independent-20261108-phase-sequence`
  exited 0, **45/45 PASS**. Full evidence is retained in that new output root's
  `result.json`; existing snapshots and historical evidence were unchanged.
- Reviewed actual observer transitions, caller arm/wait/check/finish, protocol
  seals, canonical collector history/receipt, recovered epoch and Full binding.
  The wrong-directory fallback is removed. Matching successful observer tick
  precedes action readiness; invalid proofs, duplicates, STOP, expiry and stale
  waits fail closed and retain the first terminal failure.
- Producer queue-lock capture, 250ms bound, narrow owner/status gap allowance,
  five-second terminal policy and gap freshness exclusion remain intact.
  Fake-driver timeout/cancel/forced closure checks pass; remaining owned threads: 0.
- Verifier wrote only new owned fixture evidence; no target, Unity, MCP or
  real-target tooling access occurred. Synthetic PASS establishes local tooling
  behavior only, not live Recovery/Full, freshness or contention elimination.
  Parent must remain active during future authorized user waits and promptly
  communicate STOP; an already visible prompt cannot be revoked by this software.

Planner accepted the scoped independent verdict and closed TASK-243. Retained
artifacts remain repository-maintainer-owned regression evidence until superseded.
