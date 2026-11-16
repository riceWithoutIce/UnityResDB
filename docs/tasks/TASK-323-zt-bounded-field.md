# TASK-323: ZT bounded Material / Animation field

## Status

LOCAL_PREPARATION_PASS / FIELD_NOT_AUTHORIZED

Historical status: attempts A/B/C are closed STOPs. Separately authorized package-pointer
completion and read-only reopen admission passed. The ten-call section below records the
old, non-executable plan and must not be reused; current local preparation is
[TASK-324](TASK-324-query-field-readiness.md). Original attempt results remain unchanged.

- Parent / authorized stage: E3 capacity admission (TASK-309) and scope-handover distribution (TASK-319).

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role dispatch
- Selection reason: local card preparation and narrow review are bounded documentation work; no Unity or target process is started.

## Objective

Run one bounded real-project field attempt against `F:/work/ZT/Client` for the reviewed natural scope `Assets/GameResources/Art/Scenes/Goods`. Establish whether the supported Material / Animation subset can be installed, scoped, indexed, published and read through the normal product path. Keep the result separate from full-project, performance, freshness and release claims.

## Scope

- Target: `F:/work/ZT/Client`; Unity `2022.3.47f1`.
- Candidate: `dist/0.3.0-preview.1-task319-scope-handover` (`0.3.0-preview.1`, package 168 files, runtime 244 files; release manifest SHA256 `b8b623bcf54f519407f7e9e453de13cf8a320289c9085cdf2ad4f4db1ff27268`; runtime manifest SHA256 `ed5345025483f1c37eaa3b27ef2e21998a67634b068dda726ea57c5019537dbe`).
- Reviewed scope: `Assets/GameResources/Art/Scenes/Goods`, empty excludes, supported types Material and Animation.
- Static admitted selection: 41 resources (33 Material, 8 Animation), largest source 169,465 B, selected source total 556,639 B, selected meta total 7,708 B, missing/duplicate GUID 0/0.
- Protected: all user assets and `.meta` files, old Base/generations/readers, historical STOP evidence, unrelated project state, package/runtime backups, owned service/worker/bridge state and other Unity projects.

## Authorization envelope

- Authorization source: pending one consolidated user decision for this new ZT field effect; prior ResdbTest_0 authorization does not cover ZT installation or scope changes.
- New effects requiring that decision: one target backup/install, one reviewed scope replacement, one Formal Base activation, one manual Full with 120-second configured stop budget, and one bounded read-only query connection.
- Autonomous within authorization: identity/readiness checks, exact backup verification, direct in-scope path/pin corrections, normal user close/reopen assistance, terminal evidence capture and proportional local checks.
- No automatic retry, reconnect, Recovery, Retry Service, Pause/Resume, resource edits, full-Assets indexing, or rollback that overwrites live generated state.
- First anomaly stops the field attempt. Old Base remains retained and readable on failure. Every backup, lock, process, staging and evidence path has an owner and retirement condition.

## Fixed read-only query budget

After a successful Full, use one connection for exactly these ten calls, preserving complete envelopes and checking one generation/config binding throughout:

1. Pre-operation `resdb_status`.
2. Post-publication `resdb_status`.
3. `res_search_base` page 1 for the reviewed root, all supported types, `limit=32`.
4. `res_search_base` page 2 using only the returned cursor; expect the remaining nine resources and `has_more=false`.
5. `res_get_base` for one selected Material from the page results; expect `Complete` and matching identity.
6. `res_get_base` for one selected Animation; expect `Complete` and matching identity.
7. `res_base_dependencies` for a verified fact target present in the selected generation.
8. `res_base_references` for a verified fact target present in the selected generation.
9. One `require_fresh=true` read; report the returned freshness state without converting it into a scale or performance claim.
10. One malformed-cursor rejection; expect a typed rejection and no state mutation.

No retry, cursor substitution, second connection or additional call is permitted within this frozen field attempt.

## Non-goals

Prefab, Scene, recursive graph, Enrichment, full `Assets` indexing, performance/scale, long-running stability, crash/kill recovery, formal release acceptance, and resource content modification.

## Acceptance Criteria

- [ ] Target identity, candidate/package/runtime pins, current scope/profile, active generation, pending controls, process ownership, disk and memory admission match the frozen plan.
- [ ] One exact backup/install completes with package/runtime pair and protected-state hashes verified; no unrelated state drifts.
- [ ] Normal product scope replacement commits the reviewed root and empty excludes, retains old generations, and explicitly requires the new Formal Base profile and Full.
- [ ] One manual Full publishes complete coverage for all 41 expected Material/Animation resources within the 120-second stop budget; no orphan active rows or leaked owned process/lock remains.
- [ ] One bounded connection returns coherent same-generation status, search pages, one selected Material, one selected Animation, and one-hop dependency/reverse-reference reads when valid targets exist. Freshness is reported separately.
- [ ] Complete responses, receipts, generation/config hashes, process snapshots, failure/terminal state and ownership/reclamation evidence are retained.

## Gate Classification

- Functional hard gates: identity/config/scope drift, incomplete or unpublished Full, loss of old active generation, inconsistent generation, orphan rows, unauthorized protected-state change, or unmanaged owned resource.
- External prerequisites: normal target Unity lifecycle, candidate availability, service readiness, available disk/memory and user-assisted UI controls.
- Evidence warnings: 120 seconds is an attempt budget, not a completion guarantee; static selection does not prove semantic parse or performance; freshness and full-project support remain outside scope.
- Functional verdict: BLOCKED pending authorization, then PASS/FAIL per field result.
- Evidence status: DEFERRED pending authorization, then COMPLETE/PARTIAL per result.

## Verification

- Local preparation: verify candidate manifest/runtime hash, selected-manifest counts and limits, and this card against TASK-309/TASK-319.
- Field verification: normal Project Control UI and the fixed query contract; no direct control-file editing. Preserve complete response payloads and immutable attempt evidence.
- Adjacent regression suite: none; a full repository regression is outside this field card.

## Result

**STOP / FIELD_ATTEMPT_NOT_STARTED.** The first field wrapper invocation stopped in its own
preflight because a PowerShell `TrimEnd` char-array literal was encoded as a two-character
string. No target files were written, the packaged installer was not started, and no Unity,
Service, MCP, scope, Full or Query action occurred. The exact STOP is retained in
`.codex-artifacts/task323-zt-bounded-field/attempt-stop.json` and the original installation
directory remains evidence of the stopped attempt. The wrapper was corrected locally and
passes PowerShell parser validation. Read-only preflight had observed no target Unity or
ResDB process and no pending request/claim, but the target still had the older
`task305-mutation-clock-final` runtime, old NPC texture scope, and no ResDB package entry in
`Packages/manifest.json`; these facts require fresh admission for any later attempt.
The one-attempt envelope is closed; this card is not resumed.

### Independent attempt B — STOP before target access

The user authorized a fresh independent attempt using a new evidence root and the corrected
wrapper. That attempt stopped before target access because the local evidence-root substitution
failed: the wrapper created the output directory and then interpreted its own directory as an
occupied prior attempt. No ZT file was written and the packaged installer did not start. The
STOP is retained at `.codex-artifacts/task323-zt-bounded-field-attempt-b/installation/STOP.json`.
The attempt-B wrapper was corrected locally and passes PowerShell parser validation, but this
attempt is also closed and is not rerun.

### Independent attempt C — partial installation STOP

The user authorized a third independent attempt with a new evidence root. The 21,101-file
backup completed and the packaged runtime installer exited 0, activating TASK-319 runtime
`ed5345025483f1c37eaa3b27ef2e21998a67634b068dda726ea57c5019537dbe`. The subsequent atomic
replacement of `Packages/manifest.json` failed with the Windows `File.Replace` error
`Cannot delete the file to be replaced`. The old package manifest remains in place and the
candidate temporary manifest remains at `Packages/manifest.json.task323.tmp`; no Unity,
Service, scope, profile, Full or Query operation occurred. No rollback or deletion was
performed. Complete state is retained in
`.codex-artifacts/task323-zt-bounded-field-attempt-c/installation/partial-install-state.json`.
This attempt is closed. A new task must explicitly choose recovery (restore old runtime) or
completion of the package pointer before Unity is reopened.

#### Package pointer completion — 2026-11-12

The user chose completion. With Unity and ResDB processes absent, the retained candidate
temporary manifest was written over `Packages/manifest.json` after verifying the old hash
against `backup-manifest.json`. Readback confirms the TASK-319 package path and active runtime
manifest. The temporary file is gone; no scope, profile, Full or Query action occurred. The
receipt is `.codex-artifacts/task323-zt-bounded-field-attempt-c/installation/package-pointer-completion.json`.
Unity remains closed pending normal reopen and compile/ready admission. `packages-lock.json`
has not been hand-edited; Unity package resolution owns that follow-up.

## Next

- Actor: User / Planner
- Action: decide whether to authorize a new independent field attempt after reviewing the STOP and target-state drift; do not resume this attempt.

### Post-reopen pointer-completion admission — 2026-11-12

The user normally reopened ZT and reported no compilation errors. Read-only admission
completed successfully; receipt and the bounded capture script are retained at
`.codex-artifacts/task323-zt-bounded-field-attempt-c/reopen-admission.json` and
`Capture-ReopenAdmission.ps1` in the same directory. This completes the separately authorized
package-pointer repair and post-reopen binding check; attempts A/B/C remain stopped.

- Unity resolved both manifest and lock to the TASK-319 local package. The manifest semantic
  delta from backup is solely the added `com.rice.unity-resdb` dependency.
- All 168 declared package files and 244 declared runtime files match their pinned hashes.
- Eight specifically listed protected files match backup, including settings, profile,
  active-generation pointer and the three files of the old active generation. This is not
  an all-assets or entire-backup protection verdict.
- Unity PID 29916 owns Service PID 32744 at the expected TASK-319 executable. The Service
  owner identity matches, status is idle with no error, and requests/claims are empty.
- Old NPC scope, Formal Base profile and generation
  `de360337-af0b-4b18-b75d-7d29149e383f` remain. Observation is unavailable; no freshness
  acceptance is claimed. No tool registration call or query was made.
- No target writes, scope/profile changes, Recovery, Full, MCP connection or query were
  performed by this admission. Unity remains open.

Historical clarification for attempt B: its output-root substitution failed and the wrapper
still pointed at attempt A's occupied installation directory. The earlier wording about
creating and rejecting its own directory was inaccurate. Original STOP evidence is retained.

The earlier closed-Unity and retained-temporary-manifest statements describe their historical
capture points. The temporary manifest has since been consumed by the authorized completion,
and Unity now owns the resolved lock. Next field work requires a new concrete execution
envelope; this admission does not revive the stopped scope/Full/query attempt.
