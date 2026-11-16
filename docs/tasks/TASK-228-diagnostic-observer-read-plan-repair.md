# TASK-228: Diagnostic observer overlapping read roles

## Status and authorization inheritance

COMPLETE / LOCAL REPAIR AND INDEPENDENT REVIEW PASS — 2026-11-07.
Parent: TASK-226 stopped startup; TASK-224/225
local diagnostic tooling. User instructs continued diagnostic work; user AGENTS
authorizes necessary implementation, debugging, direct repairs and proportionate
verification. TASK-227 makes this in-scope local repair autonomous. No new
consumer effects are requested or granted by this card. The stopped TASK-226
attempt stays immutable and its one-attempt live budget is exhausted.

## Objective and completion

Remove false duplicate-read refusal when a single file participates in protected,
diagnostic, historical worker or other validation roles in one Monitor tick.
Every required role must validate that cycle's successful captured bytes while
each actual target file is read at most once per cycle. Historical mutations,
new/missing diagnostics and all existing identity/control/deadline refusals stay
effective. Gap reads never substitute earlier bytes, including across cycles.

## Scope and execution plan

Create a derived candidate under repository-local
`.codex-artifacts/task228-diagnostic-read-plan-20261107/`, based on TASK-224's
diagnostic_observer.py. Preserve task224/225 scripts, pins, fixtures and all
live-attempt-226 evidence. Primary work: derived observer, focused controls,
source/content pins and concise result. Necessary direct local helpers remain
within scope. No product source/config/installed package edits, downloads,
consumer reads, process probes, Unity/MCP/Service starts or new live attempt.

Execution mode: subagent. Coder resdb.coder.standard, then read-only Verifier
resdb.verifier.standard; inherit main model/reasoning, no override. One writer,
stable handoff and narrow independent review. Actual backend metadata must not
be invented when unavailable.

## Constraints and verification

Preserve exact OWNER/STATUS native WinError 2/32 eligibility, 5-second deadlines,
sticky diagnostic/freshness flags, containment/reparse checks, fail-closed
publication, raw capture and explicit duplicate-read guard. This repair is a
read-plan correction, not a wider tolerance policy. Use only synthetic fixtures
under the new task root and actual derived Monitor/read/run methods. Verify:
overlapping protected historical diagnostics and worker/control roles; hash
mutation/new/missing diagnostics; one native read per path per cycle; later
cycles use fresh bytes; allowed gaps do not reuse bytes or clear sticky flags;
existing wrong-path/error/deadline and terminal behavior necessary regressions.
Reuse adequate TASK-224 control logic by local derivation where useful, without
overwriting its immutable fixtures/results. No broad test or gratuitous audit.

Coder records exact commands/results, first errors, candidate/source digests and
resource ownership here, then releases writer. Verifier reads stable result and
checks this defect and necessary regressions only, returning report to Planner.
All task-owned local fixtures/evidence retained for repository-maintainer
retirement; no persistent process should remain.

## Next

Autonomously implement, self-check and independently verify this local repair.
Close after focused PASS. Any later live run requires a separate unoccupied
attempt and applicable authorization; this task never resumes TASK-226.

## Coder Result — 2026-11-07

Functional verdict: PASS. Evidence status: COMPLETE for focused local controls;
independent review pending. Root cause: the protected-file loop and subsequent
diagnostic/worker/control checks read the same path separately within one tick.
The derived `_tick` uses a tick-local successful-capture map, with every role's
validation retained. Failed captures never populate it and each next tick starts
empty; no gap/cross-cycle substitution. Direct duplicate-read guard remains.
Only `_tick` changed among Monitor methods; `run` is unchanged (local AST/text
scope check). Historical TASK-224/225 inputs and TASK-226 STOP stay immutable.

- Command: `D:\python\python.exe .codex-artifacts/task228-diagnostic-read-plan-20261107/focused_controls.py`.
  First execution: 47 controls PASS, no failed local runs. Eight new controls
  cover five overlapping roles, each role's independent hash refusal,
  new/missing diagnostics with raw preservation, native-read count, fresh
  later-cycle bytes and success-to-gap-to-recovery without fallback. The 39
  inherited controls retain native error/path/deadline/sticky/terminal coverage;
  the duplicate guard is now tested by explicit repeated direct `read` calls
  because legitimate role sharing is the repaired behavior.
- Stable result and every case: task-owned `result.md`, `result.json` and
  `focused-result.json`. `derivation.diff` records the narrow change; `pins.json`
  binds nine input/candidate/control/diff files by SHA256 and size.
- No consumer reads, target writes, product/config changes, live tool calls,
  Unity/Service/MCP starts or probes. Foreground local Python commands exited;
  controls created no child process/thread/listener. Existing native read
  finally blocks close handles. Task-owned candidate/fixtures/evidence remain
  under `.codex-artifacts/task228-diagnostic-read-plan-20261107/`, retained for
  repository-maintainer retirement. Only this new root and this appended card
  result were written.
- Execution: resdb.coder.standard with native main model/reasoning inheritance,
  no override; actual backend model/resolved reasoning metadata unavailable.

Completed: local read-plan repair and focused self-check; sole writer released.
Next actor: Planner, then read-only Verifier.
Next action: narrow independent review on this stable result; no new live run.

## Independent Verifier Result — 2026-11-07

PASS, no blocking findings. Parent persists the returned read-only report
without duplicating review. Each validation role retains its checks against
this tick's successful capture; failed reads are not cached and later ticks
start empty. The underlying duplicate-read guard, exact error classification,
five-second deadlines, sticky gap flags, path checks and terminal publication
remain unchanged. Verifier checked the existing 47 control results without
rerunning them and verified nine file digests; only `_tick` changed. Candidate
SHA256: `bbdf50c15822ef23f5026c0b95ace6421da0dfe8b5753fb5c21daa5ef1b70cb9`.
No edits, consumer reads or live operation by Verifier. Dispatch used native
model/reasoning inheritance; actual backend metadata unavailable.

Functional verdict: PASS for local repair. Evidence status: COMPLETE for focused
synthetic checks and independent review; no freshness/live acceptance claim.

Completed: local repair and narrow independent review; TASK-228 closed.
Next actor: Planner.
Next action: prepare the repaired candidate's wiring for an independently
recorded future live attempt; preserve TASK-226 STOP and its exhausted budget.
