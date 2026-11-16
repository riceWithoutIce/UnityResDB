# TASK-247: Preserve guard failure diagnostics

## Status

DONE

- Parent task / authorized stage: TASK-246 diagnosis and narrow repair recommendation; user replied "ok 继续".

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at each dispatch
- Selection reason: native sharing, exception chains and immutable first-failure evidence; registered model gpt-6.1-sol.

## Objective

Repair the confirmed information loss in guard error reporting. A subsequent
failure must identify intended evidence path, actual failing operation/path,
structured exception/chain/traceback and elapsed timings so publication-lock
timeout can be distinguished from native evidence-file access failure. Preserve
existing read/share/deadline/STOP behavior; do not claim historical cause solved.

## Scope and authorization envelope

- User's continuation authorizes the proposed narrow diagnostic repair,
  proportional synthetic checks, direct dependencies and independent review.
- Primary successor files and results belong under
  `.codex-artifacts/task247-guard-failure-diagnostics/`; task card records results.
- Read-only inputs: TASK-244 evidence_guard.py; TASK-243 publication_lock.py and
  collector-tools/observe_i.py; TASK-246 actual native probes/report.
- Necessary local helper instrumentation/copies are included. Keep this a guard
  diagnostic candidate, with explicit transitive source pins and usable invocation
  guidance for later wiring. Do not rebuild the wider live preparation framework
  or add another proposed field attempt in this task.
- Preserve frozen candidates, all historical attempts/cards/evidence, product
  source, external target/process/runtime/config/Base and unrelated dirty state.
- No target reads/process lookups, Unity/MCP/Service use, install, real helpers or
  new live attempt. TASK-245 remains STOP and its live quota is consumed.
- Normal local iterations and direct finding repair/recheck are autonomous;
  no further user information is needed for this offline repair.

## Constraints

- Coder is sole writer; parent waits for stable Result. Read-only Verifier follows;
  in-scope findings route back for narrow repair without repeated approval.
- Preserve native sharing flags, missing2/3 pending treatment, 250ms acquisition
  loop/policy, parse/reparse checks, signal behavior, first-terminal latch and
  WinError32 STOP. No new evidence-read retries, stale-byte fallback, deadline
  extension, extra target access or speculative metadata behavior fix.
- Attribute validation/discovery/acquisition/native open/read/release boundaries
  before trying them. Keep intended evidence path separate from underlying lock
  path and native error filename. Timings must name what they measure; total call
  time is not acquisition time and the250ms budget is not an entire-call bound.
- Preserve original exception details and explicit cause/context, with safe cycle
  handling in serialization. Do not overwrite the initiating error with a later
  lock-release, STOP-publication or cleanup failure; retain secondary errors
  separately. Supplemental diagnostics must not silently make a failed read PASS.
- Baseline/missing paths need not emit noisy success diagnostics. Candidate helper
  behavior must remain usable by guard without changes to historical imports.
- Owned synthetic handles/threads close/join on exercised exits. Retain fixtures,
  initiating failures and source pins as repository-maintainer-owned regression
  evidence until superseded. No destructive historical cleanup or git mutation.

## Non-goals

- Identifying TASK-245's unrecorded historical holder/cause; changing contention
  behavior; product freshness, real admission or field acceptance.

## Acceptance Criteria

- [x] Actual successor Guard.step distinguishes native long-held coordination
  lock failure and exclusively held evidence file failure using exact operation,
  intended path, native filename/error codes, stack/chain and timing fields.
- [x] Empty/missing baseline and short cooperative contention remain WAITING;
  both sharing failures remain STOP and preserve the first failure on repeat.
- [x] Focused failure controls cover structured cause/context preservation,
  distinction of initiating and secondary publication/release errors, and affected
  path/parse boundaries without changing policy. Clearly label injected controls
  versus native reproductions; do not force an unrelated comprehensive test suite.
- [x] Existing inputs remain unchanged; transitive candidate pins and exact local
  commands retained; owned resources close with no unresolved cleanup.
- [x] Independent focused Verifier passes the stable implementation/evidence.

## Gate Classification

- Functional hard gates: diagnostic correctness, preserved behavior/first failure,
  actual-entry native cases and resource ownership.
- External prerequisite: none for local work; no field work authorized here.
- Evidence warning: local repair cannot reconstruct missing historical context.
- Functional verdict: PASS (offline diagnostic candidate)
- Evidence status: COMPLETE for synthetic/local scope; historical cause remains unknown

## Verification

Use the actual successor guard/native primitives on fresh synthetic fixtures.
Reuse TASK-246 controls conceptually, without rewriting historical scripts or
evidence. Run bounded focused tests and supplemental compile checks; preserve
first failed iterations. Local run counts/time estimates are planning aids.

## Result

Stable Coder Result: `.codex-artifacts/task247-guard-failure-diagnostics/RESULT.md`.
Candidate runtime: `evidence_guard.py`, `publication_lock.py`, `native_reader.py`,
`diagnostics.py`; transitive pins in `candidate-pins.json`, historical inputs match
TASK-246 hashes in `historical-input-verification.json`.

Focused final run `run-1794153433221203300/results.json`: 15/15 PASS; compile
checks passed. Actual candidate Guard.step differentiates native long-held lock
and exclusive evidence STOP using operation/path/error32/trace/timings. Missing,
empty and short contention WAITING; first failure latched even on failed STOP
publication. Structured original/chain/secondary diagnostics include release,
metadata, validation and parse boundaries. Native share flags7, missing2/3 and
250ms acquisition policy preserved. Final closure: all owned contention handles
closed/threads joined, zero target accesses and child processes. Earlier failed
and incremental runs preserved. No field work or historical cause claim.

Coder profile `resdb.coder.deep`; model/reasoning inherited main with no override;
exact runtime backend metadata unavailable, not inferred. Sources stable and
writer released.

Independent Verifier Verdict: **PASS; no remaining findings.** Profile
`resdb.verifier.deep`, reasoning inherited without override; backend metadata
unavailable. Fresh focused run `run-1794154490591787700`: **16/16 PASS**.
The P1 repair is confirmed: uncomplicated missing 2/3 remains WAITING, while a
missing primary with a release secondary becomes STOP and retains both
diagnostics. First-terminal latching, repeat-step behavior, native path/operation
attribution, and all five candidate hashes passed. No target/live/historical
state was accessed or modified; only new verifier-owned output was written.

## Next

- Actor: Planner / User
- Action: offline diagnostic repair is complete. Any future live wiring must use a fresh separately authorized attempt; TASK-245 remains STOP and its historical holder/cause is unresolved.
