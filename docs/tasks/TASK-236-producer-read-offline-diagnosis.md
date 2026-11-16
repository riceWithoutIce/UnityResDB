# TASK-236: Producer publication/read boundary diagnosis

COMPLETE / OFFLINE DIAGNOSIS AND INDEPENDENT REVIEW PASS — 2026-11-08.
Parent: closed TASK-235 STOP and late-action evidence.

## Authority and objective

User said continue after the proposed offline producer publication/read diagnosis.
This covers local source/evidence investigation, necessary isolated experiments
and focused independent review. Explain the observed producer.json WinError2,
separating proven facts, reproducible mechanisms and unresolved historical cause;
give one concrete next recommendation. Do not implement a product fix or broaden
the observer's transient exceptions merely to pass acceptance.

## Execution and scope

Execution mode: subagent. Coder resdb.coder.deep, then read-only Verifier
resdb.verifier.deep. Inherit main model/reasoning, no separate override; actual
backend metadata unavailable. One writer then stable review, no duplicate review.

Primary sources: UnityResDBFormalObservationJournal.cs, UnityResDBAtomicFile.cs,
the native reader observe_i.py, TASK-231 diagnostic observer and its prior local
ReplaceFile evidence; necessary direct writer/runtime dependencies. Sealed
TASK-235 STOP, raw native-reader evidence, source pins and late Recovery receipts
are inputs only. Outputs live in repository-local
`.codex-artifacts/task236-producer-read-diagnosis-20261108/` and this card's Result.

No consumer reads/process probe, Unity/Service/MCP/bridge/observer start, Recovery,
Full, new query, install/download, product source edits, deletion, VCS mutation or
memory write. Historical files/pins/STOPs remain unchanged. The previous attempt
cannot resume. Ordinary local diagnosis choices need no additional approval.

## Investigation and validation

Inspect the native CreateFile/read/error capture implementation, actual producer
writer's replace/locking semantics and previous ReplaceFile experiment provenance.
Distinguish current source from the installed sealed package where evidence is
already available locally; do not access consumer to fill gaps. Consider native
error correctness as well as publication races. Explain why unlocked canonical
reads differ from product locked reads without assuming a specific root cause.

Prefer existing evidence. If a bounded local experiment materially resolves a
mechanism, use actual relevant implementation/runtime available locally, exact
local temporary root, finite duration/operations and precise evidence class.
Never launch Unity/Mono from an installed Unity runtime or download dependencies.
Native/.NET imitation must be labelled accordingly; lack of reproduction is not
proof of absence. Preserve failed local controls. Do not run broad suites, weaken
five-second/250ms policies, create universal tooling or prepare a new live card.

Report concise findings, evidence limits and recommended next change or decisive
missing evidence. Local resources/handles/children close with actual exits; retained
fixtures/logs belong to repository maintainer, with ordinary task-evidence retention.
Coder releases writer after Result; Verifier checks this boundary and necessary
regressions read-only, reusing adequate experiments. Parent persists verdict.

## Coder Result — 2026-11-08

STABLE / offline diagnosis complete; writer released for focused read-only
Verifier. Source/native error capture and sealed TASK-235 timeline inspected.
Current producer/AtomicFile sources match locally sealed TASK-209 manifest bytes;
installed consumer was not read. Actual reader last-error controls returned
correct2/32 despite different seeded codes. A single bounded5s native
ReplaceFileW/actual-read_shared experiment completed760 successful replacements,
20000 complete reads and observed151 native open-error2 /191 open-error32 without
canonical deletion or writer errors. This proves a local concurrent-open
mechanism, not actual Unity Mono/historical causation. TASK-231's already-open
handle result does not cover this opening race. Product locked reads serialize
against writer; diagnostic raw producer read does not.

Recommendation: separate local implementation/design slice for canonical producer
capture under the existing queue.lock contract, with bounded acquisition/hold,
no lock creation, release before evidence I/O and fail-closed controls. No new
producer transient exception or product timing/publication change is approved or
implemented. Late Recovery was1784s after STOP and did not cause the earlier
failure. Full diagnosis/limits/commands/resource ownership and source pins are
under `.codex-artifacts/task236-producer-read-diagnosis-20261108/result.md`.
No consumer access/process probe/live/tool/Unity runtime/source repair or new live
card. Two local threads joined and explicit control handle closed; child count0.

## Independent Verifier Result — 2026-11-08

PASS, no blocking findings. Parent persists the returned report without repeating
the review or experiment. All24 digests matched; source/sealed distribution
manifest and original TASK-235 timeline were consistent. Error-capture source and
controls support the native2/32 observations. The single ReplaceFileW experiment
supports the concurrent-new-open mechanism, with Unity Mono and historical cause
explicitly unproved. Recommendation preserves strict integrity, single capture
and fail-closed behavior; acquisition/hold/closure still require implementation
and validation. Resource closure evidence and limitations are accurate. Verifier
made no edits, consumer/process access or repeated experiments. Actual backend
model metadata unavailable; settings inherited.

Functional verdict: PASS for bounded diagnosis.
Evidence status: COMPLETE for local mechanism and source comparison; historical
cause and actual Unity Mono behavior remain unproved. TASK-235 stays STOP.

Completed: offline producer read/publication diagnosis and focused independent review.
Next actor: Planner.
Next action: align a narrow offline observer capture fix using existing queue.lock,
including bounded acquisition/hold and closure, before any new live use. This
diagnosis supplies no live authority or product timing/exception-policy change.
