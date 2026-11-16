# TASK-253: Preserve readiness refusal and observer timing evidence

## Status

DONE_LOCAL_VERIFIED. Parent: TASK-252 stopped before Recovery. User aligned autonomous
Unity MCP operation and authorized continuation. Current slice is the necessary
local diagnostic correction; no new live attempt is performed or inferred.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: gpt-6.1-sol; reasoning inherited from main at each dispatch.
- Selection: concurrency, first-failure evidence and unchanged acceptance policy.

## Objective

TASK-252 lost the exact latest/ready bytes and comparison values triggering
stale_observer_readiness; latest.monotonic starts at tick entry, but existing
events do not distinguish tick work from publication waiting. Create a successor
diagnostic candidate that preserves those values and correlated same-clock
timings. Demonstrate attribution of injected delays locally without changing
the existing one-second readiness rule or claiming historical cause.

## Scope and authority

Create `.codex-artifacts/task253-readiness-timing-evidence` with successor copies
of TASK-243 phase_control.py and diagnostic_observer.py and only directly needed
diagnostic helpers/checks, plus explicit source/dependency SHA256 bindings. Reuse
unchanged dependencies by exact paths; candidate imports must unambiguously use
its own caller/observer. Original TASK-243/247/248/249/250/251/252 sources, pins,
history and evidence are protected. No rewrite of frozen files to hide drift.
No consumer read, Unity/MCP, product query, installation, real process operation,
new owner/wiring/live attempt or target state change. Owned synthetic inputs and
test processes are permitted; close all original handles/streams and report any
unresolved cleanup. Preserve unrelated repository state; no version-control action.

Local implementation, focused debugging, direct regressions and independent
narrow review are covered by continuation authority. No further user decision is
needed for these technical choices. This slice ends with a reviewed candidate;
it supplies no authority to resume or rerun TASK-252.

## Required behavior

1. Caller refusal retains the exact latest/ready bytes actually parsed (bounded
   by existing 4MiB per input), hashes, parsed input and same-clock read/comparison
   timestamps, calculated age and action/nonce/phase correlation. Never reread
   mutable latest to reconstruct a failed comparison. Terminal overwrite must not
   erase the captured sample. Do not retain unbounded normal-read history.
2. Observer adds a cycle identifier and same-monotonic-clock tick start/end and
   evidence publication/lock acquisition timings, correlated to exact latest bytes
   and cycle. Preserve original latest.monotonic meaning and existing native
   lock/sharing/deadline policy. Completion-after-publication timing belongs in a
   separate bounded append record; do not claim an embedded pre-write timestamp
   is the actual completion time. Record incremental timing so a mid-operation
   failure does not erase completed stages.
3. Preserve first failure if diagnostic serialization/publication/lock cleanup
   also fails; retain secondary failures or an owned stderr fallback. Diagnostics
   must not turn STOP into WAITING/PASS, permit retry/reconnect, relax one-second
   readiness or five-second heartbeat/250ms lock, or refresh the freshness age.
4. New diagnostic outputs have explicit limits, owner and retention disposition.
   Diagnose measured intervals only; unaccounted elapsed time is not proof of OS
   scheduling, Unity stall, storage slowdown or historical TASK-252 cause.

## Acceptance and verification

- Coder's exact entry: `D:/python/python.exe -B .codex-artifacts/task253-readiness-timing-evidence/check_diagnostics.py`.
- Synthetic controlled cases: successful ready and original refusal boundaries;
  delayed tick work; delayed publication/lock acquisition; delayed caller/read;
  exact compared sample survives mutable-file replacement and terminal overwrite;
  phase/nonce/STOP restrictions; diagnostic failure keeps initiating stale/error;
  bounded-output refusal/closure. Inject controlled clocks or owned native files,
  never access ResdbTest_0 or launch product helpers.
- One adjacent regression: original caller readiness/one-prompt/STOP behavior,
  exercised through successor methods with synthetic fixtures, not the entire
  historical behavioral suite or full repository tests.
- Stable result includes exact commands/results, changed-file digests, dependency
  bindings, actual model/reasoning disclosure and resource ownership. Independent
  read-only Verifier checks original missing evidence plus necessary regression;
  findings return for autonomous narrow fix/recheck, no expanded audit.
- Functional verdict and evidence status concern local synthetic diagnostics
  only, not field freshness, performance, bridge or release acceptance.

## Result

Coder complete; READY_FOR_READ_ONLY_REVIEW. Exclusive writer released after this Result.

- Candidate: `.codex-artifacts/task253-readiness-timing-evidence`; successor copies only.
  `stable-coder-snapshot.json` lists changed-file SHA256; `dependencies.json` binds
  unchanged TASK-243 sources/helpers by exact path and SHA256. Candidate caller and
  observer imports are explicit, with foreign-module collision rejection.
- Exact command: `D:/python/python.exe -B .codex-artifacts/task253-readiness-timing-evidence/check_diagnostics.py`.
  Exit 0, PASS 27/27 local synthetic controls; detailed names in `check-result.json`.
  Actual Monitor tick reads only owned synthetic files. Adjacent regression is
  limited to caller readiness boundaries, phase/nonce, one-prompt and STOP behavior.
- Caller preserves exact stale inputs and same-clock comparison evidence before
  terminal overwrite; observer retains incremental cycle/publication/lock timing
  and exact latest bytes/hash. Original freshness/deadline/lock policy remains.
  Primary errors survive diagnostic and lock-cleanup secondary failures.
- Limits/ownership/retention are declared in candidate README: 4MiB accepted input,
  64MiB refusal cap, 64MiB timing journal / 6MiB record. Tests own and retire their
  temporary tree, close all native handles/streams, and launch no processes/threads.
  Intentional failed-publication staging is retired with that synthetic tree.
  Candidate/result artifacts are retained under TASK-253 for review; attempt
  diagnostics require a later explicitly scoped retention decision to retire.
- Coder profile resdb.coder.deep; actual model gpt-6.1-sol, reasoning native inherited,
  with no override. No consumer/Unity/MCP/query/product helper or live run occurred;
  historical sources, pins and evidence were not modified. Historical TASK-252
  cause remains unknown. Functional/evidence verdict is local synthetic only.
- Independent read-only Verifier remains pending; this Result does not authorize
  resuming or rerunning the stopped TASK-252 attempt.

### Independent Verifier verdict

PASS for the declared missing-evidence fix and adjacent readiness/one-prompt/STOP
checks; no repair finding. All eight stable snapshot digests matched before and
after review. Independently executed the focused entry once: exit 0, 27/27 PASS.
Dependency bindings passed; caller/observer module selection was unambiguous.
Exact compared bytes/hash/parsed values and comparison timing survive replacement
and terminal overwrite; observer same-clock incremental cycle/publication/lock
timing correlates with exact latest bytes. Original tick-entry monotonic meaning,
1s/5s/250ms, phase/nonce, STOP and no-retry behavior remain unchanged. Primary and
secondary failures and output/resource bounds were checked without expanding
review. Synthetic temporary trees and handles were retired. No consumer, Unity,
MCP, product helper or live run occurred during independent verification.

Verifier model gpt-6.1-sol; reasoning natively inherited without override.
Functional verdict: PASS (local synthetic diagnostics).
Evidence status: COMPLETE for this local slice; field cause remains unproven.
Next actor: Planner, for successor wiring under applicable continuation authority;
preserve TASK-252 STOP and use fresh independent evidence for any future attempt.
