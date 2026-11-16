# TASK-237: Lock-coordinated diagnostic producer capture

COMPLETE / LOCAL DERIVED CANDIDATE AND INDEPENDENT REVIEW PASS — 2026-11-08.
Parent: TASK-236 offline diagnosis and TASK-235 STOP.

## Authority and objective

User said continue after TASK-236. Existing development/fix authority covers this
local derived-tool repair, debugging, focused checks and read-only review. Repair
the diagnostic observer's canonical `producer.json` capture so it coordinates
with the existing formal-observation `queue.lock`, without hiding missing/share
errors or changing product timing. This does not authorize a live attempt.

## Scope and protection

Create a repository-local derived candidate under
`.codex-artifacts/task237-observer-lock-20261108/`; preserve TASK-231/235/236
sources, pins, STOP evidence and product source. Modify only the derived observer
copy and directly necessary local tests/metadata/result/card. Do not access the
consumer, inspect/start processes, start Unity/Service/MCP/bridge, install,
Recovery, Full, query, delete, reset, download, VCS mutate or write memory.

The observer may open only an existing project-local
`Library/ResDB/control/formal-base-observation-v1/queue.lock` beneath the admitted
target, with no creation or replacement. Acquire it with an explicit bounded
deadline compatible with the product's 250 ms lock policy. While held, capture
one bounded `producer.json` byte sequence; release the lock before parsing,
hashing, caching or evidence I/O. Acquisition, producer read, lock release or
path/reparse failure is fatal. Do not add producer WinError2/32 to the diagnostic
gap allowlist. Keep single-capture/no-stale-reuse, five-second continuity and all
identity/phase gates.

## Verification

Coder runs focused static/source checks plus a finite local native imitation using
an exact contained temporary root and explicit handles. Verify: existing-lock
requirement (no creation), bounded acquisition, writer replacement exclusion,
one producer capture per cycle, release before evidence work, closure on success
and failure, and unchanged owner/status gap behavior. The imitation is not Unity
Mono or consumer proof and must be labelled. Preserve failures; no broad suite.

Then an independent read-only Verifier checks the changed derived observer,
source pins, controls and immediate regression only. Verifier makes no edits or
live access. Retained fixtures/resources have explicit ownership and no live
process remains.

## Completion

Functional verdict and Evidence status are both recorded. A PASS means only the
local derived observer and imitation controls pass; it does not establish the
historical cause, consumer behavior, freshness or live acceptance. Next action is
Planner decision on any separately authorized live candidate.

## Coder Result — 2026-11-08

STABLE / LOCAL DERIVED CANDIDATE PASS; writer released for independent
read-only Verifier. Candidate changes only the TASK-231 observer producer-read
seam: existing queue.lock, native OPEN_EXISTING exclusive bounded acquisition,
one producer capture, close check, release before parse/hash/evidence, and
fail-closed errors. Owner/status gap allowlist and all continuity/gates remain.
Static checks pass and final native imitation is 10/10 PASS; earlier harness
failures remain retained. Product and historical sources are unchanged; no
consumer/process/live access or product repair occurred. Full evidence,
commands, limits and resource closure: `.codex-artifacts/task237-observer-lock-20261108/result.md`.
The final focused run also forces close failure after primary producer-read
failure and after late acquisition; both close failures surface with the
primary error preserved as cause. Final candidate hash is
`fa62abe1b2f0a2727df3ae0f8811b1c7c65597bc466e066ed5e875faebc8aff3`.

## Independent Verifier Result — 2026-11-08

PASS, no blocking findings after the narrow Coder repair. The final candidate
opens only an existing queue.lock, never creates or replaces it, bounds
acquisition to 250ms, captures producer bytes once, releases before parsing or
evidence I/O, and fails closed on producer read, CloseHandle and timeout errors.
Queue-lock containment/reparse checks are present; producer WinError2/32 remain
outside the owner/status gap allowlist. Original observer, product source and
historical inputs are unchanged. Final focused run6 is 10/10 PASS, static checks
9/9 PASS, and pins/derivation diff/result match the final candidate hash.
Verifier made no edits, consumer/process access or live operation and did not
repeat adequate controls. Actual backend model metadata unavailable; reasoning
inherited.

Functional verdict: PASS for the local derived observer candidate.
Evidence status: COMPLETE for local native imitation and focused controls only;
Unity/Mono behavior, historical cause, freshness and consumer acceptance remain
unproved. TASK-235 remains STOP and no live authority is created.

Completed: lock-coordinated derived observer repair and independent review.
Next actor: Planner.
Next action: decide separately whether a new live attempt is warranted; this task
does not install or run the candidate against ResdbTest_0.
