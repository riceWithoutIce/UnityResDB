# TASK-303: Mutation adapter and local candidate

## Status

LOCAL_CANDIDATE_AND_REVIEW_PASS. The earlier incomplete local PASS is superseded
by the repaired actual-adapter core controls, formal offline candidate and final
independent review below. Parent: TASK-302 local implementation and independent
review PASS. TASK-301's single Material attempt remains STOPPED. Work used only
isolated local fixtures; no real Unity project, MCP connection, real asset or
external publication was used.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep; Verifier: resdb.verifier.deep
- Native main model/reasoning inheritance at dispatch; do not claim unreported
  backend identifiers. Coder is sole writer, then independent read-only review.

## Objective and scope

Make the TASK-302 bounded window usable by a future AI edit through a concrete,
testable Editor adapter. Prove the Service admitted the exact armed window
before allowing a single compact Material modification/save. Prepare a coherent
workspace-local package/runtime candidate and bind it to the verified source.
This work completes the previously declared local next step; it does not repeat
or resume the stopped field attempt.

Primary locations are the existing MutationWindow menu, ObservationJournal,
Capture, Service observation reader and focused controls, plus a small Editor
adapter if needed. Necessary direct dependencies and distribution validation are
included autonomously. Use existing control/identity/ownership primitives; avoid
a general edit framework, new transport or unrelated refactoring.

## Authorization and protection

The user accepted the bounded AI-latency strategy and requested continuation.
That covers local source implementation, direct repairs, isolated fixtures,
offline compilation, local packaging, debugging and proportionate review.
Protect unrelated dirty state, old candidates and immutable TASK-301/302 evidence.
Do not read or write real ResdbTest/ZT state, connect Unity/MCP, install, restart,
recover, submit Full, mutate real assets, publish externally or delete history.
No new per-run user count limit is imposed on local development; preserve failed
evidence and use distinct run identities. Seek input only for a genuinely missing
decision, expanded objective/guarantee or external effect outside this scope.

## Required behavior

- Preserve the normal five-second producer/Service fences and 30-second maximum
  target-only, single-use window. No background auto-renewal or recovery of gap.
- Arming returns a structured, explicit token/identity/target outcome. A menu
  dispatch or unverified producer-side record is not Service admission proof.
- Service emits or exposes bounded, token-bound admission through the existing
  shared control mechanism only after its real healthy admission. Bind process
  and owner/session/epoch/config identities and arm digest; failed/stale/foreign
  confirmation cannot authorize an edit. Recheck under the established lock.
- Provide a small typed/reflection-accessible Editor entry that verifies current
  binding, token, target GUID/path/type, expected input content and successful
  current Service admission before invoking one compact Material edit/save.
  The initial Material float case must reject missing property, wrong target,
  stale input, repeated/expired token or unadmitted window before mutation.
  Do not assume the prior field value or embed consumer paths/GUIDs in product.
- The action has explicit started/completed/failed ownership; no automatic second
  write or retry. Saving is not proof of callback commit or a new generation;
  preserve that distinction in the outcome and prepared operator instructions.
- No blocking Unity-main-thread wait for admission. Any planned poll/update work
  is bounded, owned and unsubscribed on success/failure/cancel/reload/quit. A
  caller may instead read admission and make a separate compact invocation.
- Keep existing published Base/observations/query wire schema semantics. Material
  and Animation remain the supported Base types, but this first concrete mutator
  may be Material-only; do not expand the live mutation matrix implicitly.
- Window, admission and action records have a named owner, bounded lifetime,
  terminal failure behavior and epoch retention path; no unowned residual state.

## Verification and delivery

Use actual shared sources with isolated adapters for unavailable Unity APIs.
Exercise not-admitted/forged/wrong-owner/replaced/stale/expired/repeated controls,
one successful compact edit/save, callback GUID and queue linkage, and failures
before and after save. Run the existing TASK-302 and necessary observation
regressions; compile the complete current Editor against installed 2022.3.62f3
assemblies without starting Unity. Persist full outcomes and source hashes.

Prepare a fresh local distribution through the existing formal offline publisher
and Verify-Distribution entry when feasible; no new dependency adoption/download.
Verify exact package/meta/runtime source closure, production-vs-harness boundary
and necessary candidate invocation wiring. If candidate generation is blocked,
report the exact blocker and retain a reviewable local adapter; never label stale
runtime as current or silently skip a required gate. Use the toolchain environment
wrapper for SDK calls, preserving persistent environment and process state.

Outputs: `.codex-artifacts/task303-mutation-adapter-candidate/`, this card, and
an immutable publisher-owned local release if built. Retain results until task
supersession; build/fixture intermediates are then reclaimable with this task.

## Result and next

### Final result (2026-11-10)

LOCAL_CANDIDATE_AND_REVIEW_PASS. Original six review findings are closed on the
six-file frozen repair manifest. Each token now has a deterministic durable
action claim before mutation, and the complete admission/window/head/process/
project/config/source/property/value checks run under the queue lock. The
adapter rejects dirty targets and no-op/nonfinite changes, saves only the target
with `SaveAssetIfDirty`, records terminal failures without suppressing cleanup
errors, and retains old-epoch action ownership. Service/producer closure, gap,
expiry and epoch changes retire their owned pending state. Arming exposes a
structured identity/token/target/digest result. Ordinary five-second fences and
the 30-second target-only window remain unchanged.

- Actual shared adapter core + isolated `IMaterialHost`: 94 assertions PASS,
  `adapter-repair-04.log`. This does not execute native Unity AssetDatabase.
- TASK-302 regression: 81 PASS, `adapter-repair-regression302.log`.
- TASK-189 regression: 31/95/88 PASS, `adapter-repair-regression189.log`.
- Harness build: 0 warnings/errors, `adapter-repair-build.log`.
- Complete native Editor wrapper compile against Unity 2022.3.62f3 references:
  exit 0, `editor-compile/compile-repaired.log`; existing USG0001 information only.
- Formal `Publish.ps1 -Offline` including `Verify-Distribution.ps1`: exit 0,
  `publish-offline-repaired.log`. No online restore/download was used.
- Local immutable candidate:
  `dist/0.3.0-preview.1-task303-mutation-adapter-final/release.json`.
  Release manifest SHA256:
  `58b348ba317388923ad899d6c7fe3cd693b287605d65498d7f9c53155704035b`.
- Candidate closure: 161 package files / 244 runtime files / 149 Editor files;
  exact inventory and hashes, Editor/meta closure and 154 frozen source entries
  unchanged, with historical feed and copied feed unchanged. `candidate-closure.json`.
- Independent read-only review: PASS, `review-final.md`, bound to
  `adapter-repair-source.json`; packaging preflight separately retained as
  `review-packaging-preflight.md` (42 local archives, 94 canonical NuGet hashes).

Unless stated as a dist path, evidence names above are under
`.codex-artifacts/task303-mutation-adapter-candidate/`. `result.json` is the compact
index; `source-freeze.json` binds the full Editor and relevant direct dependencies.
Direct dependencies added to this slice include the focused harness/csproj link,
portable provider lock and toolchain lock selection. Unrelated dirty provider
lock bytes were preserved. Initial failures and initial superseded verdicts
remain retained below rather than being replaced with successful evidence.

TASK-303 owns retained fixtures, build/compile products, feed copies and reports
until supersession; rebuildable intermediates may then be reclaimed. The formal
publisher owns staging retirement and the immutable dist candidate. No owned
background poll, Unity subscription or live connection was created here.

Next boundary is a separately scoped consumer install and real callback/
generation acceptance; this local PASS does not establish Unity native save,
automatic maintenance, freshness or large-project readiness. Prospective compact
usage and evidence boundaries are in `operator-notes.md`. The prior TASK-301 live
attempt stays stopped; this result does not resume it or grant a new attempt.

### Continuation review (2026-11-10)

The first independent source review found actual adapter replay possible before
callback delivery or after save failure (fresh action IDs did not claim the token),
an incomplete locked validity/head check, all-assets saving, and missing actual
adapter execution in the 14 Journal-only controls. These are in-scope repair
items; the earlier `LOCAL_IMPLEMENTATION_PASS_WITH_PACKAGING_BLOCKER` verdict
is withdrawn. The repair uses the same authorization and preserves all earlier
failed fixtures/evidence. Read-only review returns only to these findings.

The offline feed was located in the existing TASK-277 local publisher state.
42 nupkg files were copied and SHA256 verified into this task's new publisher
root, with provenance retained in `feed-provenance.json`. No download was used.
Locked restore exposed a portable-vs-win-x64 provider lock mismatch; the formal
toolchain now selects an explicit portable lock for the portable tests graph and
retains its existing explicit win-x64 lock for the production graph. Existing
dirty provider lock bytes were preserved. The formal offline restore passed;
see `restore-offline-verified.log`. Packaging waits for the repaired source freeze.

### Initial self-check evidence (superseded verdict)

Implemented the durable Service admission and the Editor-side one-shot Material
adapter. The mutation window now persists `owner=editor-ai`; the shared reader
requires that owner, and the Service admission binds the token, arm digest,
target, editor identity, service identity and current epoch. The adapter checks
binding/scope/GUID/source hash/property/value and a live durable admission before
one `SetFloat` + `SaveAssets`; it records started/completed/failed action state
and never waits, retries or treats saving as a callback/generation proof.

Evidence:

- `.codex-artifacts/task303-mutation-adapter-candidate/build-final.log` — harness
  Release/win-x64 build, 0 warnings and 0 errors.
- `.codex-artifacts/task303-mutation-adapter-candidate/task303-focused.log` —
  `TASK303_MUTATION_ADAPTER_PASS 14`; result is under the isolated fixture
  `.../runs/task303-local-06/cases/task303-mutation-adapter/result.json`.
- `.codex-artifacts/task303-mutation-adapter-candidate/task302-regression.log` —
  `TASK302_MUTATION_WINDOW_PASS 81`.
- `.codex-artifacts/task303-mutation-adapter-candidate/task189-regression-fixed.log` —
  `TASK189_OBSERVATION_PASS 31`, `TASK189_PRODUCER_DIAGNOSTICS_PASS 95`, and
  `TASK189_OBSERVATION_DIAGNOSTICS_PASS 88`. The diagnostics focused assertion
  was aligned with the already-emitted v2 `exception_message` member.
- `.codex-artifacts/task303-mutation-adapter-candidate/editor-compile/compile-final.log`
  and `RiceWithoutIce.UnityResDB.Editor.task303.dll` — complete current Editor
  csc compile against Unity 2022.3.62f3 assemblies; exit 0 (the compiler emits
  only the existing `USG0001` informational message).

Offline packaging was attempted through the formal publisher and stopped at the
declared toolchain boundary: `Restore.ps1 -Offline` reports `Offline feed is
missing. Run Restore.ps1 -Initial online first.` No `dist` release was created;
the exact output is retained in
`.codex-artifacts/task303-mutation-adapter-candidate/publish-offline.log`.
The candidate therefore remains source-and-harness verified, not a packaged or
installable release. A future live sequence is outside this card and must carry
its own authority, fresh evidence root and bounded call/effect budget.
