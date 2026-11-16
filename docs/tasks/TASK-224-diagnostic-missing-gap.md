# TASK-224: Diagnostic missing-file sampling gap

## Status and authorization

COMPLETE / LOCAL IMPLEMENTATION AND INDEPENDENT VERIFIER PASS — 2026-11-06. Parent: TASK-223.
User continued after the recommendation to implement and validate a bounded
diagnostic classification. Execution mode: subagent, sequential exclusive Coder
then independent read-only Verifier, inheriting main model/reasoning; actual
backend metadata unavailable. Ordinary debugging and direct fixes are covered.

## Independent Verifier closeout

2026-11-06 — PASS, no blocking findings. All 248 sealed pins and five direct
inputs verified; implementation, 39 focused results, strict classification,
five-second deadlines, sticky outputs and native reader closure agree. No test
rerun or consumer access. Report:
`.codex-artifacts/task224-diagnostic-missing-gap-20261106/verifier-report.md`.
Local implementation and review are complete. A fresh independently scoped live
attempt remains separate; TASK-222 is not resumed.

## Scope

Create a new diagnostic observer and isolated controls under
`.codex-artifacts/task224-diagnostic-missing-gap-20261106/`, deriving from the
sealed TASK-222 observer. Keep old tools/evidence immutable. Product sources,
formal observer and freshness contract remain unchanged. Task card is the only
versioned edit. No target-project reads/writes, Unity/Service/MCP, installation,
release, Recovery, Full, reconnect, or new live attempt.

## Behavior

Permit WinError 2 and existing WinError 32 only from the actual read_shared
operation on exact committed OWNER/STATUS relative paths, after normal
containment/reparse validation. No WinError 3/5/33, broad OSError swallowing,
path-check exception, other file or malformed JSON exception is permitted.
One read per file per polling cycle; no within-cycle retry or cached-byte
substitution. Preserve native error code/path/context in each gap record.

Continuous missing/sharing failures on a path share the same five-second
deadline; switching error codes never resets it. At or beyond the deadline
stop, including when the next attempted read succeeds or another path delays
its next observation. Recovery before expiry can resume diagnostics but never
erases earlier events. Every externally consumed latest/gap/terminal result
must explicitly carry diagnostic_gap_seen and freshness_eligible, false whenever
a gap has occurred. Never manufacture continuity, baseline/applied evidence or
freshness PASS. Strict formal observer first-anomaly behavior is unchanged.

## Verification and lifecycle

Run focused deterministic controls against the actual new Monitor/read/run
code, with injected native error and monotonic clocks where appropriate. Label
injection separately from TASK-223 natural evidence. Exercise both approved
paths/error classes, short recovery, exact five-second/exceeded/recovered-late
deadlines, alternating error codes/paths, no retries, permanent missing,
unapproved producer/active paths, WinError 3/5/33 and malformed data, containment
and reparse refusal, sticky freshness flags on normal-stop/error outputs, and
gap-free output. Use task-owned fixture files only. Reuse existing helper and
small local Python checks; no SDK/download or new natural contention experiment.
Preserve failures and correct routine local issues without new approval.

Close owned handles/processes/tasks on all exits. Retain task-owned source
snapshots, synthetic inputs, full results and pins for review; repository
maintainer owns later explicit retirement. Stable Coder Result records exact
commands, original errors, evidence class and resource closure. Then one
read-only Verifier checks frozen scope and direct regressions; focused in-scope
finding repairs/recheck are autonomous. Do not rerun adequate passing checks.
Local PASS does not authorize or establish live freshness acceptance.

## Stable Coder Result

2026-11-06: local implementation and 39 isolated actual Monitor/read/tick/run
controls PASS. New diagnostic tool only; historical observer/product/consumer
unchanged. Exact OWNER/STATUS native read error 2/32 classification, sticky
freshness exclusion, five-second bound before/after reads and across paths,
late-success refusal, single read per cycle, fail-closed malformed/unapproved
inputs, and external latest/readiness/normal/error outputs covered.

Full evidence, predecessor/derived hashes, original CRLF derivation failure and
source/dependency pins retained under
`.codex-artifacts/task224-diagnostic-missing-gap-20261106/` in result.md,
focused-result.json, derivation.json and pins.json. Ordinary derivation line
ending correction occurred before output creation; no failed controls or test
reruns. Synthetic native errors/clocks/reparse classification are deterministic
controls, not new natural contention or historical evidence. One physically
missing task-owned file separately exercises actual native error 2.

No SDK/download, child processes, worker threads, consumer, Unity/Service/MCP,
installation, release, Recovery/Full or new live attempt. Read handles close via
the existing helper's finally. Retained fixture/evidence ownership passes to
repository maintainer for explicit post-review retirement. Writer released;
next actor is independent read-only Verifier, without repeating natural tests.
