# TASK-246: Offline guard sharing failure diagnosis

## Status

DONE

- Parent task / authorized stage: TASK-245 stopped live attempt; user said "好的 我们先定位".

## Execution Profiles

- Execution mode: subagent
- Coder: none
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at dispatch
- Selection reason: independent read-only diagnosis of native sharing/lock behavior and limited historical evidence. Registered model gpt-6.1-sol.

## Objective

Locate the failure boundaries and reproducible mechanisms behind TASK-245 guard
WinError 32, and distinguish demonstrated source defects/synthetic reproduction
from what the historical first-failure record actually proves. Return a concise
diagnosis and smallest justified repair recommendation; do not implement it.

## Scope and authorization

- User authorizes offline diagnosis only, including bounded synthetic native-file
  probes and separately owned diagnostic scripts/evidence in
  `.codex-artifacts/task246-guard-sharing-diagnosis/`.
- Read-only primary inputs: TASK-244 evidence_guard.py, TASK-243 publication_lock.py,
  phase_control.py, diagnostic_observer.py, observe_i.py; TASK-245 owner.ps1,
  first-failure/closure/observer and protocol receipts. Read historical TASK-239
  lock controls only if directly useful. Do not broad-scan generated evidence.
- Protected: product/candidate source, historical cards/attempts/evidence, external
  Unity project and process state, user files and unrelated dirty checkout state.
- No target reads, process lookups, Unity/MCP/Service connections, live retry,
  policy/timeout changes, production repair or weakening STOP/diagnostic rules.
- No new user interaction is needed for bounded offline diagnosis. Source-policy
  changes or repairs return to the user after the consolidated report.

## Questions and hypotheses

- What operations can throw WinError 32 before Guard.step records a successful
  source read, including path/reparse checks, lock discovery/metadata, native
  acquisition/release and native evidence open/read?
- Does the 250ms publication-lock bound cover every operation, or can metadata
  probes on the exclusively held lock fail before the acquisition loop? This is
  a hypothesis, not a historical-cause assertion.
- Can the exact unmodified Guard/publication helper reproduce the recorded
  failure shape using positively owned synthetic files/handles? Measure duration,
  retain attempted evidence path, underlying exception filename/traceback and
  exact phase, including evidence-lock vs evidence-file contention controls.
- What historical attribution is impossible because the guard retained only
  repr(error) and completed_reads={}, and what minimal diagnostics would close it?

## Constraints and ownership

- Verifier is read-only on all existing implementation/cards/evidence and returns
  one consolidated report. It may create only new task246 diagnostic scripts,
  fixtures and report; parent appends final task status/verdict. No Coder stage.
- Prefer actual existing guard/helper entry points and native handles. Runtime
  instrumentation is diagnostic only, clearly labeled, and must not substitute
  altered behavior for the primary unmodified reproduction.
- Use one focused native probe set with meaningful baselines; expand only if an
  observed result justifies an adaptive check. Do not run a whole legacy suite.
- Own and close every synthetic handle/thread, join bounded waits, preserve first
  failed probes. Avoid child processes unless demonstrably necessary. Retained
  scripts/results belong to repository maintainer for failure diagnosis/regression
  until superseded; disclose any incomplete release with exact next action.

## Acceptance Criteria

- [x] Explain guard read ordering and all relevant WinError32 boundaries with exact source references.
- [x] Retain focused actual-entry synthetic probe results, timing, full exceptions and resource closure, or explain why reproduction was not possible.
- [x] Separate confirmed local mechanism/source defect, historical evidence and remaining unknowns; do not name an unobserved historical holder/file as proven.
- [x] Recommend the smallest repair/diagnostic change justified by findings without implementing it or changing the native sharing policy.
- [x] No target access or historical/source mutation; consolidated report is bound to explicit input hashes.

## Gate Classification

- Functional hard gates: evidence-accurate diagnosis, faithful actual-entry probes, protected-state/ownership constraints.
- External prerequisite: none for offline work.
- Evidence warning: reproducing the same failure shape cannot establish historical occurrence without missing path/trace evidence.
- Functional verdict: PASS (requested offline diagnosis complete; historical root cause INCONCLUSIVE)
- Evidence status: COMPLETE for bounded probes; historical attribution remains limited

## Verification

Read the task-specific source/evidence and execute a bounded local probe script.
Record commands/hashes, native hold/release timing and exceptions, and whether
instrumentation was used. Routine probe corrections are autonomous within this
diagnosis scope; report delays and initiating failures. No production repair.

## Result

Read-only diagnosis completed. Report:
`.codex-artifacts/task246-guard-sharing-diagnosis/report.md`.
Profile `resdb.verifier.deep`, registered dispatch model `gpt-6.1-sol`, reasoning
inherited without override; actual runtime ID/numeric setting unavailable to role.

- Actual unchanged Guard.step/native-handle probes: empty baseline WAITING in
  6.061ms; 80ms short held publication lock WAITING in 86.469ms; 350ms long held
  lock STOP in 365.119ms including STOP publication; exclusively held evidence
  ready.json STOP in 11.061ms. Both failure mechanisms produce the historical
  PermissionError32 repr and completed_reads={} shape.
- Confirmed diagnostic defect: original exceptions retain filename; repr loses
  that attribute. The historical guard record cannot distinguish acquisition
  timeout from evidence native-open denial, attempted destination or holder.
- Metadata-before-acquire hypothesis was not reproduced: held-lock is_file,
  is_symlink, is_junction and unchanged lock_for all succeeded on the tested
  Python3.13/Windows environment. No speculative metadata repair is justified.
- Exact commands:
  `D:/python/python.exe -B .codex-artifacts/task246-guard-sharing-diagnosis/probe.py`,
  `D:/python/python.exe -B .codex-artifacts/task246-guard-sharing-diagnosis/adaptive.py`,
  `D:/python/python.exe -B .codex-artifacts/task246-guard-sharing-diagnosis/untraced.py`.
  Direct untraced behavior/timing and separately labeled trace instrumentation
  results are retained. An initial adaptive invocation NameError occurred before
  fixture/handle creation and is preserved separately.
- All 12 original input hashes unchanged; 12 synthetic native handles closed,
  seven timed threads joined, no child processes or unresolved cleanup. Only new
  task246 diagnosis scripts/evidence were created. No target reads/process
  lookups/Unity/MCP/live operations or implementation repairs occurred.
- Recommendation only: retain exact operation/intended path, structured original
  exception filenames/code, full stack/chain and elapsed timings; preserve first
  failure and secondary-error separation. No timeout/share-policy changes or new
  retries, and no claim that either synthetic mechanism is the actual TASK-245
  historical cause. TASK-245 remains stopped; late ack does not establish freshness.

## Next

- Actor: User / Planner
- Action: align whether to implement the narrow diagnostic-information repair. Diagnosis is complete; no implementation or new live attempt was started.
