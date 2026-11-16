# TASK-329: Publication read contention

## Status

LOCAL IMPLEMENTATION AND INDEPENDENT NARROW REVIEW PASS. TASK-328 field attempt and its one save, successor and first gap remain immutable.

- Parent task / authorized stage: TASK-328 / E4 Animation capability direct defect repair.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: bounded Service classification and real-store focused controls. Actual backend model/reasoning metadata are unavailable and are not assumed.

## Objective

When the already-validated producer chain is continuous but the derived active publication pointer cannot be read due only to native Windows sharing/lock violation32/33, return unavailable/applied_binding_invalid without inventing producer observation loss. Preserve original heartbeat advancement, five-second fence, immutable old gap and every other validation failure.

TASK-328 first-gap identifies publication_validation/active-generation.json/HRESULT32 after a real callback and complete successor, with heartbeat age241.7ms. It does not identify the conflicting holder. This task corrects the classification of that exact path rather than claiming to remove all I/O contention.

## Scope

- `FormalBaseObservationStore.cs`, validation-only focused controls/Program entry, this card, task-owned `.codex-artifacts/task329-publication-read-contention/`.
- Only active-generation.json pointer byte reads may translate native32/33 to temporary unavailable. Manifest, malformed JSON, permission, chain, identity, other I/O and existing gap behavior stay fail closed.
- Protect Journal/Editor, lock budgets, TASK-327/328 and all earlier evidence/candidates, consumers, assets, old generations and current latched gap.

## Authorization envelope

- Current user continuation of aligned E4 capability covers necessary local direct defect correction, self-checks and independent narrow review.
- No target access, Unity/MCP, installation, distribution, Recovery, Full, save or live attempt here. No historical STOP is resumed or changed.
- Ordinary implementation/test corrections remain autonomous. No user interaction required for this local slice.

## Constraints

- Busy pointer cannot produce fresh/online proof, clear old gap or manufacture heartbeat advancement. Actual producer heartbeat validated before pointer read may advance the original lease as before.
- Continued pointer busy with genuine timely producer advancement stays unavailable. Stalled producer still passes through the original five-second gap check before pointer access.
- Release triggers complete next-capture producer/head/chain/process/applied/pointer/manifest validation, not cached fresh.
- No generalized IOException suppression or timing relaxation; no new framework or wire fields. Local fixtures and retained source/logs have TASK-329 ownership until explicit evidence retirement; disposable validation runs use existing manager cleanup.
- Coder sole writer, stable Result then read-only Verifier; guarded SDK entry and cached offline restore only.

## Non-goals

Historical holder attribution, Editor contention, broad I/O changes, release/install/live reacceptance or complete Animation freshness acceptance.

## Acceptance Criteria

- [x] Actual Windows exclusive pointer lock yields unavailable without gap after valid full publication; release/full reread becomes fresh.
- [x] Actual Store-derived busy before/after query observations reject require_fresh; positive query otherwise fresh.
- [x] Timely heartbeat across more than five seconds of pointer busy does not invent a gap, but stalled producer does; old gap persists.
- [x] Bad pointer JSON, manifest/other I/O and previous queue-lock focused controls retain fail-closed behavior.
- [x] Proportional build/controls and owned-resource cleanup pass with stable pins ready for review.

## Gate Classification

- Functional hard gates: no false fresh/cleared gap, exact pointer-read scope, intact validation and five-second continuity.
- Functional verdict: PASS for the local bounded pointer-read classification.
- Evidence status: WARNING; no installed/live reacceptance, historical holder unknown.

## Verification

Use actual Windows FileShare.None active-pointer lock, real Journal/Store, complete generated empty SQLite publication and explicit fixture applied/fence/prepared records. Query proof uses real Store captures. Reuse TASK-327 focused controls as necessary acquisition regression, without its92-case diagnostic suite. Cached offline harness build and existing ownership/environment guards; no consumer data or product process.

## Result

2026-11-12 local Coder PASS. Native model/reasoning inheritance used; actual backend model and reasoning metadata unavailable and not asserted.

The only production change is a local catch around the two reads of active-generation.json in `CaptureSnapshotCore`, after producer/head/chain/process/heartbeat and applied/fence validation. Only native IOException HRESULT32/33 returns unavailable/applied_binding_invalid/Online=false. JSON parsing failures, manifest reads and all other exception paths stay under the original fail-closed handling. No cached proof, heartbeat manufacture, gap clearing, acquisition policy or timing relaxation was added. No diagnostic file/schema/framework was added. Normal pointer content mismatch retains its original unavailable behavior.

Added validation-only `Task329PublicationReadControls` and a guarded Program selector. **30/30** new controls passed using real Journal, Store and a complete generated empty SQLite publication. Bound fixture fence/prepared/applied records seed the controlled baseline explicitly: this is a real capture/query test, not an ordinary worker or ConfirmPublished acceptance. Positive actual Store/query returns fresh. Windows FileShare.None pointer contention returns unavailable, release fully revalidates and returns fresh; actual producer heartbeats across more than5.4seconds of held pointer remain unavailable without gap. Stalled producer crosses the unchanged five-second check before reading the pointer and remains latched after release. Query before/after busy refuses require_fresh; JSON, manifest sharing, manifest hash mismatch, other pointer I/O, chain corruption, cancellation and old gap behavior are covered. **33/33 TASK-327** acquisition controls also passed; its92diagnostic suite was not rerun because that path was unchanged.

Exact command: `& .codex-artifacts/task329-publication-read-contention/run-focused.ps1 -RunId task329-local-01`. Required harness/dependency build exited0 with zero warnings/errors; focused invocation exited0. First local run passed in52.981seconds, no failed local run or retry. Locked restore used the existing offline feed/cache with audit disabled; guarded SDK entry compared persistent User/Machine environment and restored process variables. Owned validation run was removed by its manager. Retained task evidence contains182fixture files (2898099bytes), source snapshot, logs and cleanup receipts, owned by TASK-329 until explicit evidence retirement. No background listener, bridge, worker, Unity, consumer or installation was created.

Real Windows sharing violation32 is exercised; native lock violation33 is an exact source branch without a separately forced OS case. The narrow second pointer hash read uses the same catch but was not independently scheduled after a successful first parse. Historical field holder remains unknown. TASK-328's gap is untouched; this result does not establish complete post-save Animation fresh queries or solve all I/O contention.

Stable source and evidence bindings are in `.codex-artifacts/task329-publication-read-contention/result.json` and `stable-manifest.json`.

## Next

- Actor: Planner.
- Action: report the local fix and actual field boundary; a later paired candidate/reacceptance must preserve the stopped attempt and current Animation reference. No further consumer effects under this task.

## Independent closure

Verifier PASS with no blocking findings, bound to `fc01ef5743245372f34ef9280247f08586db90f4aa885e2a851998918c25d674`. All198 stable files/current sources, actual30+33 controls, build and cleanup evidence match. See [review](../../.codex-artifacts/task329-publication-read-contention/review.md). No tests were rerun and no target was accessed by review. Limits above remain, including no installed candidate or field freshness acceptance.
