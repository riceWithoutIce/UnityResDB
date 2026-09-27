# TASK-061: Fixture Full Rebuild gate

## Status

BLOCKED

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Active actor: `User/Planner`
- Active writer: `none`

## Execution Profiles

- Execution mode: `session`
- Coder: `resdb.coder.deep` (bounded Stage B toolchain repair only)
- Verifier: `resdb.verifier.deep`
- Selection reason: one operational path spans immutable Runtime activation,
  manual Unity admission and a single Full Rebuild; each needs durable evidence
  and a separate user decision gate. Verifier reviews a stable result only.

## Objective

Prove the current `full_rebuild_v1` source can be installed into the exact
FixtureProject Runtime and exercised through the one Project Control Full
Rebuild entry, producing a correct, queryable, policy-scoped generation. This
is a bounded small-project correctness gate, not the representative 100k+
resource performance acceptance.

## Stages And Authorization

1. **A: read-only admission (authorized now).** Bind the exact checkout and
   FixtureProject; record package/source identity, active installed Runtime,
   Unity/MCP and Service/Worker readiness, Console baseline, current active
   generation and protected state. Decide whether current Runtime contains
   TASK-059's `full_rebuild_coverage_v1` implementation. No Runtime, process,
   configuration, index or source mutation.
2. **B: Runtime publish/activation (separate user approval).** If Stage A
   shows the Runtime is stale, use the supported project-local side-by-side
   `Publish.ps1 -ProjectRoot` flow once. Verify immutable release manifest,
   active pointer and `Start-UnityResDBMcp.ps1 -ValidateOnly`; retain old
   releases. No cleanup or overwrite. Any necessary bridge/Service transition
   must be explicitly identified before its own approval; an active pointer
   change alone does not prove a live process loaded the new Runtime.
3. **C: operational admission and one manual Full Rebuild (separate user
   approval).** Confirm new Runtime/process identity, project scope/coverage,
   idle single-Worker admission, Console Error baseline and no conflicting
   request/claim. User manually clicks Project Control `Full Rebuild` once.
   Do not invoke legacy Snapshot Build or auto-retry. Observe within a bounded
   600-second window; if it exceeds that window or becomes uncertain, report
   and await User direction rather than killing Unity/Service/Worker.
4. **D: read-only result review.** Bind the exact command, Worker, receipt,
   generation, active pointer and query outputs. Check coverage v1 policy,
   old-active preservation on failure, SQLite integrity, staged/claim cleanup,
   Search/Get/Dependencies/References completeness, phase timing and peak
   memory. Verifier performs a frozen-scope review of the stable result.

Stage A authorization does not authorize B, C or D's operational reads beyond
the resulting run. Each later stage has one explicit User/Planner gate; no
stage silently falls back to another route.

## Scope

- This checkout and its repository-local `FixtureProject`.
- Current local package and project-local Runtime/bridge/Project Service only.
- One supported side-by-side Runtime publish if separately authorized.
- One Project Control `Full Rebuild` if separately authorized.
- Bounded read-only validation of the resulting local Fixture generation.

## Constraints

- Preserve unrelated dirty source, `.codex`, package/settings and all existing
  FixtureProject `Library/ResDB` evidence. No Runtime cleanup, `git add`,
  commit or push.
- Do not query AIServer Memory/Wiki. Git/staging state is source-disclosure
  evidence, not a product acceptance gate.
- No large/representative project read, Dataset/Forensic Capture, legacy
  Snapshot Build, full regression or second Full Rebuild.
- Do not start, stop, reload or reconfigure Unity/MCP/Service/Worker without
  the corresponding explicit operational authorization. User controls the
  manual Full Rebuild click.
- Stop on project-binding drift, mismatched Runtime identity, Console Error,
  conflicting worker/claim, publication inconsistency, cleanup uncertainty,
  timeout or first failed step; preserve the original error and immutable
  evidence. No retry within the same stage.

## Acceptance Criteria

- [ ] Supported Runtime release containing current source is manifest-verified
      and activated without altering the prior release; a fresh launcher and
      required live process identities agree with that release.
- [ ] Project Control's sole user Full Rebuild maps to canonical
      `full_rebuild_v1` and `full_rebuild_coverage_v1`, not `full_index`,
      Incremental, Forensic Capture or legacy Snapshot Build.
- [ ] One Worker launch and bounded source-epoch completion produce the
      expected terminal result, lifecycle/timing receipts and atomically
      published generation, or fail closed with prior active unchanged.
- [ ] Published generation/result/receipt/pointer/SQLite and query responses
      agree on policy, identity, digests and completeness. Deferred large YAML
      does not claim complete outgoing relations.
- [ ] Console Error remains zero and owned request/claim/staging cleanup
      converges. Record phase timings and peak memory without claiming the
      representative `<=600s` product target from Fixture data.

## Gate Classification

- Functional hard gates: wrong route/Runtime, missing source identity,
  incorrect policy/query completeness, unsafe publication, SQLite corruption,
  unretired owned state or loss of prior active on failure.
- External prerequisites: current Runtime must be deployed and freshly loaded;
  exact FixtureProject Unity/MCP binding and separate user authorization for
  operations.
- Evidence warning: no standalone fresh Editor compile receipt from TASK-060;
  record it if naturally produced here, but do not run extra tests solely for
  that receipt.
- Performance: Fixture timing is diagnostic. Representative 100k+ `<=600s`
  remains a separate TASK-058 product gate.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Result

Append one immutable result per stage with exact source/Runtime identity,
commands or UI action, elapsed time, original errors, cleanup and NOT RUN
scope. Planner does not mark a later gate passed from an earlier stage.
Verifier reviews only a stable operational result; findings return once to
User/Planner and do not dispatch Coder directly.

## Next

- Actor: `User/Planner`
- Action: review the Stage C manual publication, later active coverage
  mismatch and missing Worker timing before authorizing any further work.
- Gate: no second Full Rebuild, Runtime publish/cleanup, process control or
  corrective changes. Remaining Stage D checks are deferred.
- Dispatch status: `awaiting_post_run_evidence_disposition`.

## Stage A Result - 2026-09-26

- Verdict: `PASS` for read-only admission; Runtime update is required before
  an operational Full Rebuild. No later stage is authorized by this result.
- The FixtureProject package manifest resolves `com.rice.unity-resdb` through
  the checkout-local package. Source HEAD is
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82` with TASK-059/060 changes
  still in the disclosed working tree; staging is empty. Git state was not
  used as a product pass/fail gate.
- The active project-local Runtime pointer selects an immutable release built
  on 2026-09-22. Its manifest SHA-256 matches the pointer exactly:
  `0e31d49514f5b116f044ab6c5bfd788b587781914b7e99e3b493ea997182d763`.
  The installed Project Service DLL is also dated 2026-09-22, before the
  TASK-059 scoped-coverage source changes. This release cannot serve as
  evidence for those later changes.
- One Unity Editor instance is connected to the exact FixtureProject root,
  Unity `2022.3.47f1`. Editor state is fresh/idle, not compiling, not
  reloading, and no test is running; Console Error count is `0`.
- Three observed Fixture-bound Sidecar processes all execute from the old
  active release. The persisted Service owner has a live active lease; its
  latest status is `idle`, worker phase `complete`, not paused or dirty, with
  no last error. An active generation is present (11 assets, 21 edges).
  External request and claim directories each contain zero files.
- The output volume has more than 100 GiB free. No resource tree was
  enumerated; no source/.meta content, private Dataset or generation database
  was opened. No Runtime, process, Unity/MCP, index, configuration or Git
  mutation was performed.
- Decision: one supported side-by-side publish/activation is needed. It must
  retain the old release and currently running processes. A new active pointer
  alone will not update those loaded processes, so their controlled transition
  and fresh Runtime identity require a separate later gate before Full Rebuild.
- Next actor: `User`. Next action: decide whether to authorize exactly one
  Stage B supported Runtime publish/activation into FixtureProject, with
  manifest/pointer/launcher validation and no cleanup or process control.
  Dispatch status: `awaiting_stage_b_authorization`.

## Stage B Result - Attempt 1 - 2026-09-26

- Stage verdict: `PARTIAL`; overall task is `BLOCKED` before activation.
  User authorized exactly one supported side-by-side publish to FixtureProject.
  It was invoked once in Windows PowerShell 5.1, without `-Offline`, using
  `Publish.ps1 -ProjectRoot <FixtureProject>`. No retry was performed.
- Locked online restore completed, followed by Release/win-x64 self-contained
  Sidecar publish. `Verify-Distribution.ps1` then failed while calling
  `Assembly.GetTypes()` on the production Unity YAML Provider DLL:
  `ReflectionTypeLoadException: Unable to load one or more of the requested
  types. Retrieve the LoaderExceptions property for more information.`
  The command exited `1`. `Install-ClientRuntime.ps1 -Activate` and launcher
  `-ValidateOnly` were not reached. The output did not include LoaderExceptions,
  so the exact missing type/dependency is not established.
- The verifier script loads the target assembly in-process. The chosen shell
  was Windows PowerShell 5.1 on .NET Framework 4.8, while the Provider and
  Sidecar projects target net10.0; PowerShell 7.6 on .NET 10 is available.
  This is a strong host-compatibility hypothesis, not a proved root cause.
- Post-failure read-only checks: active pointer still selects the prior
  2026-09-22 release with the same manifest digest; all three observed
  Sidecar processes still execute from that old release. The new attempt was
  never activated. The failed attempt-owned release directory was not fully
  removed; its `win-x64` child retains exactly three DLL files. No manual
  cleanup was attempted. This is a separate failure-cleanup gap.
- NOT RUN: fresh launcher validation, bridge/Service transition, Unity/MCP
  control, Full Rebuild, query/SQLite acceptance, representative resources,
  performance, Git stage/commit/push or AIServer Memory/Wiki. No source,
  package/settings or old Runtime files were intentionally changed.
- Next actor: `User/Planner`. Next action: decide a bounded repair/diagnostic
  path for publish-host compatibility and owned failed-release cleanup before
  authorizing a new publish attempt. Do not retry or remove the three files
  automatically. Dispatch status: `awaiting_failure_disposition`.

## Stage B Toolchain Repair - Authorized 2026-09-26

This is a new, bounded repair attempt after the immutable Stage B Attempt 1
failure. User authorization covers Coder implementation and a subsequent
read-only, focused Verifier review. It does **not** authorize another real
FixtureProject publish, activation, removal of the failed release, or any
Stage C operation. The operational TASK-061 status remains `BLOCKED` until a
separately authorized publish succeeds.

### Frozen repair scope

- Reject a host that cannot safely inspect the net10.0 distribution before
  restore, output creation or pointer mutation. Cover direct Publish,
  Verify-Distribution and Install-ClientRuntime entry points so an indirect
  call cannot bypass this guard. A compatible PowerShell 7/.NET 10 host may
  continue. Do not downgrade the target Runtime or weaken distribution checks.
- On `ReflectionTypeLoadException`, report bounded, actionable
  `LoaderExceptions` (type and message) while preserving the primary failure.
  Avoid retaining an in-process assembly lock across failed-release cleanup;
  use an isolated verification process or an equivalent proven release-safe
  design.
- If a newly created, positively owned attempt fails before activation,
  remove only that attempt's generated release. Check exact path ownership,
  reparse boundaries and active-pointer protection. If cleanup fails, disclose
  it separately and preserve the original publish error. Never delete an old,
  active, live-process, unknown-owned or pre-existing release.
- Add deterministic synthetic fixtures for incompatible-host rejection,
  loader-error disclosure where feasible, failed-attempt cleanup and pointer
  preservation, including a cleanup-failure diagnostic boundary. Existing
  successful side-by-side behavior must remain intact.

Allowed implementation surface: `Tools~/resdb-mcp/scripts/Publish.ps1`,
`Verify-Distribution.ps1`, `Install-ClientRuntime.ps1`, their shared
`Toolchain.Common.ps1` if necessary, and the directly related
`Test-RuntimeSideBySide.ps1` fixture. Coder may append its immutable Result
to this card. Any other file or contract change requires a new User/Planner
decision. Preserve all other dirty worktree content and protected local state.

### Bounded validation and stop rule

1. Capture HEAD, changed-file list and relevant source hashes before testing.
2. Parse the touched PowerShell scripts, then run the synthetic
   `Test-RuntimeSideBySide.ps1` once under a compatible host. Its cleanup may
   touch only its newly owned synthetic test root. Do not run real `Publish.ps1`
   against FixtureProject, a build, Unity/MCP, Service or Full Rebuild.
3. On the first failed command, record the original error and stop. No retry
   or automatic next attempt. Record test counts, cleanup result, source drift,
   staging state, exact NOT RUN scope and next handoff in the Coder Result.
4. Verifier independently reviews only this frozen repair and its adjacent
   synthetic evidence from the stable Coder snapshot. Findings return to
   User/Planner; Verifier does not change source or re-run operational publish.

The failed release from Attempt 1 remains untouched for a separate User
decision. A focused repair PASS is only admission to request another Stage B
publish authorization; it is not Runtime or Full Rebuild acceptance.

## Stage B Toolchain Repair - Coder Result - Attempt 2 - 2026-09-26

- Status: `PARTIAL`; the single authorized synthetic command failed on its
  first assertion and the stop rule was applied. No retry, real publish,
  activation, cleanup of the Attempt 1 release, Unity/MCP, build, Service or
  Full Rebuild was performed.
- Source binding: checkout HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, branch
  `codex/resdb-development`, staging count `0`. The compatible execution host
  was PowerShell Core `7.6.5` on `.NET 10.0.11`.
- Changed implementation files are limited to the authorized surface:
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Toolchain.Common.ps1`,
  `Publish.ps1`, `Verify-Distribution.ps1`, `Install-ClientRuntime.ps1`, and
  `Test-RuntimeSideBySide.ps1`; this append-only Result is the only task-card
  change. Pre-test SHA-256 and post-failure SHA-256 were unchanged:
  - `Toolchain.Common.ps1`:
    `8e237fbb344cffcbf84e674f6684dc00e56b8542b8715800b27b5f465a887cfc`
  - `Publish.ps1`:
    `81c794cfb43c263927fab6ed92db585af66b8c60424bba99871b1bb8693ce70f`
  - `Verify-Distribution.ps1`:
    `a972204111c14523431111db42cf0d90749a50a76260b50990eebab97a15ae55`
  - `Install-ClientRuntime.ps1`:
    `5a5a816825202f7943035c65d04121c01ddb991c06843435755ab0bba45a58a5`
  - `Test-RuntimeSideBySide.ps1`:
    `26bdc6e97d6e288b74b26dbd67e37b58a1117766e63e5e2182b467e7b7851436`
- Static validation: PowerShell AST/parse passed for all five touched scripts.
  The implementation now has an early compatible-host guard on all three
  entry points, bounded LoaderExceptions formatting for
  `ReflectionTypeLoadException`, isolated Verify/Install verification from
  Publish, and fail-closed cleanup for only a newly created release after
  canonical/reparse/active-pointer checks. Cleanup diagnostics are kept
  separate from the original publish error.
- Exact focused command and result:
  `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  -> exit `1` on the first assertion at fixture line 9:
  `Incompatible host was accepted by Verify-Distribution.ps1.` The synthetic
  Verify script copied into the fixture did not itself source/call the new
  host guard, so this is a fixture wiring failure. The command stopped before
  the remaining 8 assertions; no result count is claimed.
- Cleanup: the fixture's `finally` removed only its newly generated synthetic
  work root. The pre-existing failed Stage B release and all protected
  FixtureProject/Library/ResDB evidence were not accessed, removed, or
  modified. No real publish output or active pointer was changed.
- NOT RUN after the first failure: the remaining synthetic incompatible-host
  entry-point assertions, loader-error disclosure fixture, side-by-side
  activation/launcher checks, failed-attempt cleanup, cleanup-failure
  diagnostic, full focused result count, Verify/Install production entry
  execution, Runtime activation, Unity/MCP, Service/Full Rebuild, real or
  representative resources, Git stage/commit/push, and Verifier review.
- Original error: `Incompatible host was accepted by Verify-Distribution.ps1.`
  Residual risk: the production changes are not accepted by this bounded
  fixture until its copied synthetic Verify entry point is wired to the same
  host guard. Per the task contract, this attempt ends here and no automatic
  Attempt 3 is started.
- Next handoff: `User/Planner`; action: decide whether to authorize a new
  attempt after reviewing this fixture-wiring failure; gate: no retry or
  Verifier dispatch from this PARTIAL result; dispatch status:
  `blocked_on_new_authorization`.

## Stage B Toolchain Repair - Attempt 3 Authorization - 2026-09-26

User authorized one new attempt solely for the Attempt 2 synthetic fixture
wiring failure. Keep the Attempt 1 and Attempt 2 reports immutable. The only
implementation file allowed to change is
`Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`;
Coder may append its Result to this task card. Preserve the five-script
Attempt 2 implementation and all unrelated dirty state.

- Make the fixture's copied `Verify-Distribution.ps1` source/call the existing
  synthetic compatible-host guard before its synthetic verification outcome,
  matching the production entry-point contract. Do not weaken the three-entry
  rejection assertion, skip a fixture, change production scripts, or alter
  Runtime/package behavior. If further production failure is found, stop and
  return it to User/Planner rather than expanding this attempt.
- Before testing, record HEAD, staging, exact changed files, and pre-test
  SHA-256 of the fixture and four production scripts. Parse the touched
  fixture. Run `Test-RuntimeSideBySide.ps1` once under compatible PowerShell
  Core, with its generated test root bounded to the existing synthetic
  ownership/cleanup path. Recheck source hashes, staging and cleanup after.
- First failure or cleanup uncertainty ends this attempt as `PARTIAL`: retain
  the original error, do not retry, and do not dispatch Verifier. On a stable
  focused PASS, append an immutable Coder Result with exact counts and NOT RUN
  scope; then Planner serially dispatches `resdb.verifier.deep` for read-only
  review of the Attempt 2 production changes, this fixture correction, and
  adjacent synthetic evidence.

No real FixtureProject publish, failed-release cleanup, Runtime activation,
Unity/MCP/Service/Worker operation, build, Full Rebuild, Git stage/commit/push,
or AIServer Memory/Wiki query is authorized. Even a focused PASS does not
authorize a Stage B publish retry; that remains a separate user decision.

## Stage B Toolchain Repair - Coder Result - Attempt 3 - 2026-09-26

- Status: `PARTIAL`; the single authorized synthetic command passed the repaired
  incompatible-host fixture wiring, then failed on the first later assertion.
  The stop rule was applied. No retry and no Verifier dispatch were performed.
- Source binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging count `0`. Existing
  unrelated dirty and protected local state was preserved.
- Changed implementation file: 
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`.
  The generated synthetic `Verify-Distribution.ps1` now sources the copied
  `Toolchain.Common.ps1` and invokes `Assert-ResDBCompatibleHost` before its
  synthetic verification outcome. No production script was changed.
- Hash binding (pre-change fixture hash from Attempt 2 -> post-attempt hash):
  `Test-RuntimeSideBySide.ps1` 
  `26bdc6e97d6e288b74b26dbd67e37b58a1117766e63e5e2182b467e7b7851436` ->
  `98443f2c5d41582fe42c0b85d79d4ff0fd219bd21caacb0bbf73afd3e0a88e7a`.
  Production hashes remained unchanged: `Toolchain.Common.ps1`
  `8e237fbb344cffcbf84e674f6684dc00e56b8542b8715800b27b5f465a887cfc`,
  `Publish.ps1`
  `81c794cfb43c263927fab6ed92db585af66b8c60424bba99871b1bb8693ce70f`,
  `Verify-Distribution.ps1`
  `a972204111c14523431111db42cf0d90749a50a76260b50990eebab97a15ae55`,
  `Install-ClientRuntime.ps1`
  `5a5a816825202f7943035c65d04121c01ddb991c06843435755ab0bba45a58a5`.
- Static validation: PowerShell AST/parse `PASS` for the touched fixture.
- Exact focused command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  -> exit code `1`. The incompatible-host entry-point assertions completed;
  the first subsequent failure was `Failed publish retained its owned release
  directory.` after the synthetic `fixture_distribution_failure` path.
  Therefore no complete `passed/total` count is claimed.
- Cleanup: the fixture `finally` removed its newly owned synthetic root;
  `.codex-artifacts/runtime-side-by-side` had no remaining generated run root.
  Protected FixtureProject/Library/ResDB evidence and the pre-existing failed
  Stage B release were not accessed or modified.
- Original error: `Failed publish retained its owned release directory.`
  This is a production-side cleanup behavior exposed after the fixture wiring
  correction and is outside the one-file fixture-only authorization.
- NOT RUN after first failure: remaining synthetic assertions, a complete
  focused result count, any real publish or activation, build, Unity/MCP,
  Service/Worker/Full Rebuild, real or representative resources, Git
  stage/commit/push, and Verifier review.
- Next handoff: `User/Planner`; action: review the newly exposed production
  cleanup failure and decide whether to authorize a separate repair. Gate:
  `blocked_on_new_authorization`; dispatch status:
  `no_verifier_contact_due_to_partial`.

## Stage B Cleanup Boundary - Planner Read-Only Review - 2026-09-26

No test was rerun and no Runtime or FixtureProject state was touched. The
observed failed-publish assertion is about the release directory list, not
only the published `win-x64` files. `Publish.ps1` creates
`releases/<attempt>/win-x64`; its catch calls
`Remove-ResDBOwnedReleaseAttempt` with that `win-x64` path. The helper removes
only that child, leaving the newly created empty `releases/<attempt>` parent.
The synthetic helper mirrors this behavior, so the fixture's release-list
comparison detects the leftover parent. This is a local cleanup-boundary
omission under the existing side-by-side contract, not evidence that the
Full Rebuild coverage contract needs redesign.

The same catch uses `Write-Error` to report cleanup failure before rethrowing
the original publish error. Under the script's stop-on-error policy, that may
replace the original exception; the cleanup-failure fixture was not reached
in Attempt 3, so this remains a tightly adjacent unverified risk. Any next
repair must prove both initiating-error preservation and separate cleanup
diagnostics rather than assuming them from source shape.

After two focused repair attempts on this publication flow, pause automatic
patching per the workflow's repeated-repair review. Recommended decision:
authorize one bounded repair under the existing contract to remove only the
newly owned empty attempt parent after its child is safely removed, make
cleanup-error reporting non-masking, and align the synthetic fixture with
those exact semantics. Preserve active, old, unknown, pre-existing and
Attempt 1 releases. A new attempt needs one focused synthetic run, first
failure stop, then read-only Verifier review only on a stable PASS. No real
Stage B retry or Full Rebuild follows automatically.

## Stage B Toolchain Repair - Attempt 4 Authorization - 2026-09-26

User accepted the bounded cleanup-semantics repair recommended above. This
new attempt leaves all earlier results immutable and does not change the
Stage B operational authorization. Allowed implementation files only:

- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Toolchain.Common.ps1`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`

Coder may append an immutable Result to this card. Do not alter the other
production scripts, package/Runtime contents, contracts, or unrelated dirty
files. Keep one exclusive writer in this checkout.

### Frozen behavior

- A failed publish before activation may remove only the release created by
  that invocation. After its `win-x64` child is safely removed, remove its
  exact newly owned attempt parent only if it exists as an ordinary directory
  and is empty. Refuse path/reparse/ownership ambiguity; never traverse or
  delete active, old, unknown, pre-existing, live-process or Attempt 1
  releases. A cleanup failure remains visible and does not justify broader
  deletion or a retry.
- The initiating publish/verification error remains the primary terminal
  error when cleanup also fails. Emit a distinct bounded cleanup diagnostic
  without a terminating write that masks the initiating error.
- Align the synthetic fixture's cleanup helper with the exact production
  semantics. Preserve the existing incompatible-host, failed activation,
  pointer, reparse, side-by-side, cleanup-failure and launcher assertions;
  add only adjacent assertions needed to prove parent cleanup and original
  error preservation. Do not weaken or skip them.

### One bounded validation chain

Record HEAD, staging, allowed-file hashes and exact changed files before
testing. Parse all touched scripts, then run the existing
`Test-RuntimeSideBySide.ps1` once under compatible PowerShell Core. Its
generated root and cleanup remain synthetic and bounded. On the first
failure, timeout, source drift or cleanup uncertainty, stop as `PARTIAL` and
record the original error; no retry or automatic Attempt 5. Recheck hashes,
staging and synthetic cleanup, and append the exact result/NOT RUN scope.
Only a stable focused PASS goes to `resdb.verifier.deep` for a read-only review
of the frozen host, diagnostic and cleanup contracts plus immediate synthetic
regression. Verifier does not run a real publish or modify files.

No real FixtureProject publish, failed-release cleanup, Runtime activation,
Unity/MCP/Service/Worker operation, build, Full Rebuild, Git stage/commit/push,
or AIServer Memory/Wiki query is authorized. A focused PASS only permits a
separate User decision about a new operational Stage B publish attempt.

## Stage B Toolchain Repair - Coder Result - Attempt 4 - 2026-09-26

- Status: `PARTIAL`; the single authorized synthetic command failed on its
  first assertion and the stop rule was applied. No retry and no Verifier
  dispatch were performed.
- Source binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging count `0`.
  Unrelated dirty files and protected local state were preserved.
- Allowed implementation files changed:
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1`,
  `Toolchain.Common.ps1`, and `Test-RuntimeSideBySide.ps1`.
  The production helper now validates the owned release parent and removes
  only empty, ordinary directories created by the attempt after child cleanup.
  Publish cleanup diagnostics use non-terminating error output so the original
  publish exception remains primary. The synthetic helper mirrors the bounded
  parent cleanup and cleanup-failure seam.
- Hash binding (pre-attempt -> post-attempt):
  `Publish.ps1`
  `81c794cfb43c263927fab6ed92db585af66b8c60424bba99871b1bb8693ce70f` ->
  `6089a127ae66447c8dd1af4dfbda5bd24775f9cbeb865ad6a9063e1825035d4e`;
  `Toolchain.Common.ps1`
  `8e237fbb344cffcbf84e674f6684dc00e56b8542b8715800b27b5f465a887cfc` ->
  `1f4d50fb365a6dc64bc8f7d98fd336b5c924dfdc80850b552c646f649b957c1f`;
  `Test-RuntimeSideBySide.ps1`
  `98443f2c5d41582fe42c0b85d79d4ff0fd219bd21caacb0bbf73afd3e0a88e7a` ->
  `20ca0e58d4cfe1d8380de1aa6ead3f061e382ffb58138b4942f9f9e4c246ef29`.
- Static validation: PowerShell AST/parse `PASS` for all three touched
  scripts.
- Exact focused command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  -> exit code `1`. First error:
  `Incompatible host was accepted by Verify-Distribution.ps1.` The run ended
  before any parent-cleanup, cleanup-diagnostic, or result-count assertion.
- Cleanup: the fixture `finally` left no generated directory under
  `.codex-artifacts/runtime-side-by-side`; no real publish, existing failed
  release, FixtureProject, or Library/ResDB evidence was accessed or changed.
- Original error: `Incompatible host was accepted by Verify-Distribution.ps1.`
  This occurred before the newly authorized behavior was exercised and is
  retained without retry or speculative expansion.
- NOT RUN: all remaining synthetic scenarios and count, real publish or
  activation, build, Unity/MCP, Service/Worker/Full Rebuild, real or
  representative resources, Git stage/commit/push, and Verifier review.
- Next handoff: `User/Planner`; action: review the unexpected first fixture
  assertion failure and decide whether to authorize a further bounded attempt.
  Gate: `blocked_on_new_authorization`; dispatch status:
  `no_verifier_contact_due_to_partial`.

## Stage B Synthetic Verification Boundary - Planner Read-Only Review - 2026-09-26

No test was rerun. Attempt 4 stopped before exercising its target cleanup
assertions because the first incompatible-host Verify assertion failed. That
same scenario passed in Attempt 3, and the copied Verify script still visibly
sources the synthetic common helper and calls its host guard. The current
receipt gives only the aggregate assertion message, not the individual child
process exit code and bounded error output. It therefore cannot distinguish a
real guard regression from child-process/fixture orchestration behavior.

This is now a verification-design problem: one long synthetic chain hides the
first child-process cause and repeatedly consumes the sole run before the
newly repaired behavior is reached. Do not weaken the host guard or infer a
cleanup PASS/FAIL from Attempt 4. Recommended next decision is a separate
bounded diagnostic of the synthetic harness: record each child process's
exit status and bounded stderr, verify environment propagation, and isolate
the host-rejection and failed-publish-cleanup scenarios while retaining all
existing assertions. Only after this evidence identifies the first broken
boundary should a production repair or one fresh focused validation be
authorized. The Stage B real publish and Full Rebuild remain blocked.

## Stage B Synthetic Host Diagnostic - Authorized 2026-09-26

User authorized one bounded diagnostic to determine why Attempt 4's first
synthetic host-rejection assertion disagreed with Attempt 3. This is not a
new production repair or a retry of the complete side-by-side fixture. Only
`Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
may be edited, solely to add an opt-in diagnostic mode. Existing normal-mode
assertions and production scripts must remain unchanged. Coder may append an
immutable Diagnostic Result to this card.

- The diagnostic mode creates only the fixture's own synthetic project and
  scripts, then runs the three existing incompatible-host entry-point probes
  once each. Capture each child process's exact exit code and bounded stderr
  (at most 4 KiB per child), plus the known synthetic
  `RESDB_TEST_INCOMPATIBLE_HOST` value as observed in a child. Do not emit
  arbitrary environment variables or private paths in the task card.
- Report which probe first diverges and whether the cause is environment
  propagation, child-process invocation/exit-code capture, synthetic entry
  wiring, or still unknown. Do not change an assertion based on this result.
- Capture HEAD, staging and hashes of the fixture and four production scripts.
  Parse the touched fixture, run exactly one diagnostic-mode command under
  compatible PowerShell Core, and verify the owned synthetic root is removed.
  On first error or cleanup uncertainty, stop and preserve the original
  diagnostic output. No automatic second run.

Do not run the normal `Test-RuntimeSideBySide.ps1` suite, Verifier, real
FixtureProject publish, Attempt 1 cleanup, Runtime activation, Unity/MCP,
Service/Worker, build, Full Rebuild, Git stage/commit/push, or AIServer
Memory/Wiki query. After this diagnostic, User/Planner chooses whether a
fixture correction, production repair, or one fresh focused validation is
warranted; none is automatically authorized.

## Stage B Synthetic Host Diagnostic - Coder Diagnostic Result - 2026-09-26

- Status: `PARTIAL`; the one authorized diagnostic command completed and
  identified the first broken boundary, but the retained stderr cap was
  implemented in characters rather than encoded bytes for one probe. No retry
  or automatic repair was performed.
- Source binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging count `0`.
  Only `Test-RuntimeSideBySide.ps1` changed in this diagnostic.
- Static validation: fixture PowerShell AST/parse `PASS`. Fixture hash before
  and after the diagnostic command:
  `eadae8dec6a61369d46e6c0d9c0c2e167bcfba9cb6d6824ddb8d4e1bc95add13`.
  Production hashes were unchanged from the Attempt 4 binding.
- Exact command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1 -Diagnostic`
  -> exit code `0`.
- Probe evidence (each child was launched once with
  `RESDB_TEST_INCOMPATIBLE_HOST=1`): `Publish` exit `1`, observed child value
  `<missing>`, stderr `4102` UTF-8 bytes; `Verify-Distribution` exit `0`,
  observed child value `<missing>`, stderr `825` bytes; `Install-ClientRuntime`
  exit `1`, observed child value `<missing>`, stderr `3128` bytes. The first
  divergence is `Publish` (and the same generated helper parse error appears
  in all three probes). The bounded stderr text reports a parser error in the
  generated synthetic `Toolchain.Common.ps1` parent-cleanup expression:
  missing closing `)` in the `if (@(Get-ChildItem ...).Count ...)` form. This
  means the child never reached the host guard, so the missing observed
  environment value is an orchestration consequence, not evidence that the
  host guard failed. Verify's zero exit code despite parser stderr is the
  exit-code divergence that caused Attempt 4's first aggregate assertion.
- The requested stderr cap was intended as 4 KiB but `Publish` measured
  `4102` encoded bytes because the diagnostic retained 4096 characters. This
  is recorded as a diagnostic implementation limitation; no raw stderr or
  machine path is copied into this task card.
- Cleanup: the diagnostic `finally` removed its newly owned synthetic root;
  no generated directory remained under `.codex-artifacts/runtime-side-by-side`.
  Protected FixtureProject/Library/ResDB evidence and existing releases were
  not accessed.
- NOT RUN: normal side-by-side suite, any production repair or rerun, real
  publish/activation, build, Unity/MCP, Service/Worker/Full Rebuild, real or
  representative resources, Git stage/commit/push, and Verifier review.
- Next handoff: `User/Planner`; action: decide whether to authorize a fixture
  syntax/capture-bound repair. Gate: `blocked_on_new_authorization`;
  dispatch status: `no_verifier_contact`.

## Stage B Toolchain Repair - Attempt 5 Authorization - 2026-09-26

User authorized one fixture-only correction based on the preceding diagnostic.
Keep all prior Results immutable. The only implementation file allowed to
change is
`Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`;
Coder may append its immutable Result to this card. Do not modify the four
production scripts or unrelated dirty files.

- Correct the missing closing parenthesis in the generated synthetic
  `Toolchain.Common.ps1` cleanup expression. Parse the generated synthetic
  scripts after materialization and before invoking any child entry point;
  a generated-script syntax error must stop the fixture with a clear reason.
- Enforce the diagnostic stderr retention limit as at most 4096 UTF-8 bytes,
  not 4096 characters. Keep the diagnostic mode opt-in and its known-value
  environment check; do not broaden diagnostic output to private environment
  data or machine paths.
- Preserve all nine normal side-by-side assertions, including host rejection,
  active-pointer protection, owned attempt cleanup, cleanup-failure original
  error preservation, and launcher behavior. Do not weaken or skip a case.

Before testing, record HEAD, staging, exact changed files and hashes for the
fixture and four production scripts. Parse the touched outer script and
materialized synthetic scripts. Run exactly one normal-mode
`Test-RuntimeSideBySide.ps1` under compatible PowerShell Core; do not rerun the
diagnostic mode. Verify the synthetic owned root is removed and recheck source
hashes/staging. First failure, source drift, timeout or cleanup uncertainty
ends the attempt as `PARTIAL` without retry or automatic Attempt 6. A stable
focused PASS goes serially to `resdb.verifier.deep` for read-only review of
the frozen host, diagnostic and cleanup behavior plus immediate regression;
Verifier does not run real publish or change files.

No real FixtureProject publish, pre-existing failed-release cleanup, Runtime
activation, Unity/MCP/Service/Worker operation, build, Full Rebuild, Git
stage/commit/push, or AIServer Memory/Wiki query is authorized. A focused and
Verifier PASS only permits a separate User decision about a new operational
Stage B publish attempt.

## Stage B Toolchain Repair - Coder Result - Attempt 5 - 2026-09-26

- Status: `COMPLETE` for the authorized synthetic fixture correction. The
  normal side-by-side suite passed once; no diagnostic rerun, retry, or
  Verifier dispatch was performed by Coder.
- Source binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging count `0`.
  The only implementation file changed was
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`.
- Changes: corrected both generated synthetic common cleanup count
  expressions with explicit subexpression parentheses; added a fail-closed
  AST parse gate for every materialized `.ps1` before any child entry point is
  invoked; and changed opt-in diagnostic stderr retention to accumulate at
  most 4096 UTF-8 bytes while continuing to drain the child stream. Normal
  assertions and all four production scripts were unchanged.
- Static/source binding: outer fixture PowerShell AST/parse `PASS`; the normal
  run's materialized-script gate parsed all generated scripts before probes.
  Fixture hash before -> after:
  `eadae8dec6a61369d46e6c0d9c0c2e167bcfba9cb6d6824ddb8d4e1bc95add13` ->
  `cca5395706d7a3465dfe7449202d808b1a80a353403838fd576f34a2ae7e0202`.
  Production hashes remained unchanged: `Publish.ps1`
  `6089a127ae66447c8dd1af4dfbda5bd24775f9cbeb865ad6a9063e1825035d4e`,
  `Toolchain.Common.ps1`
  `1f4d50fb365a6dc64bc8f7d98fd336b5c924dfdc80850b552c646f649b957c1f`,
  `Verify-Distribution.ps1`
  `a972204111c14523431111db42cf0d90749a50a76260b50990eebab97a15ae55`,
  `Install-ClientRuntime.ps1`
  `5a5a816825202f7943035c65d04121c01ddb991c06843435755ab0bba45a58a5`.
- Exact validation command (the sole run):
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  -> exit code `0`; result `RUNTIME SIDE-BY-SIDE RESULT passed=9 total=9`.
  The output included the expected `fixture_distribution_failure` diagnostics
  from intentional failed-publish and cleanup-failure scenarios; their
  assertions passed and the final count is complete.
- Cleanup: the fixture `finally` removed its owned synthetic root; post-run
  generated run-root count under `.codex-artifacts/runtime-side-by-side` was
  `0`. No real FixtureProject, existing release, or Library/ResDB evidence
  was accessed or changed. Staging remained empty.
- NOT RUN: `-Diagnostic` mode, real FixtureProject publish or activation,
  pre-existing release cleanup, build, Unity/MCP, Service/Worker/Full
  Rebuild, real or representative resources, Git stage/commit/push, and
  external Verifier review.
- Next handoff: `Planner`; action: serially dispatch `resdb.verifier.deep`
  for read-only review of Attempts 2/4 production changes plus this fixture
  correction and adjacent synthetic evidence. Gate:
  `focused_synthetic_pass`; dispatch status: `ready_for_verifier`.

## Stage B Toolchain Repair - Verifier Review - 2026-09-26

- Verdict: `PASS_WITH_FOLLOW_UP` for the bounded synthetic/toolchain-repair
  gate. No P0/P1 finding. This is admission to request one separately
  authorized real Stage B publish, not a Runtime publication, activation,
  Full Rebuild or overall TASK-061 PASS.
- Reviewed branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging empty. All five
  current script SHA-256 values exactly match the Attempt 5 Coder Result;
  synthetic run-root child count remains `0`. Verifier made no file changes.
- [P2 / FOLLOW-UP] `Publish.ps1` proves the `win-x64` leaf was absent before
  creation but not that its attempt parent was absent. The cleanup helper may
  delete a pre-existing empty parent in a rare ID collision/pre-seeding case.
  This is not a normal fresh-ID blocker, but the frozen no-pre-existing-release
  promise is not fully proved (`Publish.ps1:34-41`,
  `Toolchain.Common.ps1:103-136`).
- [P2 / FOLLOW-UP] `Verify-Distribution.ps1:151-169` truncates each
  `LoaderException` message to 512 characters but does not bound the total
  exception count or aggregate output. The diagnostic is actionable, while
  its total-boundedness claim remains open.
- [P2 / EVIDENCE WARNING] The 9/9 failed-publish cleanup cases execute a
  fixture-local helper mirror (`Test-RuntimeSideBySide.ps1:121-165`), not the
  production helper. They prove the synthetic orchestration, pointer and
  cleanup/error contract; production ownership/reparse branches were reviewed
  from source, not directly executed by this receipt.
- Verified source shape: the host guard precedes substantive work in all
  three entry points; Publish invokes Verify/Install in isolated child
  processes; cleanup diagnostic is non-terminating before the initiating
  error is rethrown. Attempt 5 parses materialized scripts before probes and
  caps retained diagnostic stderr at 4096 UTF-8 bytes while draining output.
  The sole normal synthetic run remains exit `0`, 9/9, with owned root removed.
- NOT RUN by Verifier: AST/test rerun, real Publish/Verify/Install or Runtime
  activation, existing failed-release cleanup, build/restore, Unity/MCP,
  Service/Worker, Full Rebuild, real/representative resources, performance,
  full regression, stage/commit/push.
- Next actor: `User/Planner`. Next action: decide whether to authorize exactly
  one real Stage B publish attempt with these P2 items retained as explicit
  non-blocking risks. No operational action is authorized by this review.

## Stage B Publish Attempt 2 - Authorization And Preflight - 2026-09-26

User accepted the three Verifier P2 limits above only for one bounded real
FixtureProject side-by-side publish attempt. They remain follow-ups, not
general release acceptance. Execute `Publish.ps1 -ProjectRoot <FixtureProject>`
once under PowerShell Core/.NET 10 using the current checkout source. On the
first failure, preserve the original error and stop: no retry, manual cleanup,
old-process transition, Unity/MCP action or Full Rebuild. On success, verify
the new immutable release manifest, active pointer and fresh launcher
`-ValidateOnly` read-only. A pointer change alone does not prove any existing
Sidecar or Service loaded the new Runtime; that requires a separate gate.

Preflight: active pointer still selects the 2026-09-22 release and its
manifest SHA-256 matches the pointer. Five observed Fixture-bound Sidecar
processes all execute from that old release; their count changed from Stage
A's three and is disclosed without process control. External request and
claim counts are both zero. The prior failed release from Attempt 1 still
contains three DLL files and remains untouched. Host is PowerShell Core
7.6.5 on .NET 10.0.11; output volume free space is about 120 GiB. Staging is
empty, existing dirty source and local state are preserved. This preflight
does not authorize Stage C or a manual Full Rebuild.

## Stage B Publish Result - Attempt 2 - 2026-09-26

- Verdict: `PASS` for the single supported side-by-side publish and active
  pointer/launcher checks; overall TASK-061 remains `BLOCKED` at the live
  Runtime/Stage C authorization gate. The command ran once under PowerShell
  Core 7.6.5/.NET 10.0.11, online, without `-Offline`:
  `Publish.ps1 -ProjectRoot <FixtureProject>`; exit `0`, elapsed about 18.5 s.
  Restore, Release/win-x64 self-contained publish, distribution validation,
  install and active-pointer activation all completed. No retry.
- New immutable release:
  `releases/20260926T152438911Z-32dd85d080f7/win-x64`. Manifest SHA-256
  `2b62de4a6b38c3819d82ae043d275eb75fc740ade5da016e9bacb1c74c81d7d3`
  equals the new active pointer's declared digest. All 245 manifest file
  entries were rechecked against actual lengths and SHA-256: 245 matched,
  0 mismatches. The new Project Service DLL SHA-256 is
  `729fd7ea7c87a8a4cb2e6a428a19bd6f9a3eea7309422649248d78ae81738beb`.
- The fresh project-local launcher with `-ValidateOnly` returned exit `0`
  and resolved the new release's `UnityResDB.Sidecar.exe`. The active pointer
  file SHA-256 after activation is
  `36e030f75d0d3bd4fdea085395ffcadebe029d1a65af83f176ac2bacd37eb6cf`.
- The prior 2026-09-22 release remains intact. The Attempt 1 failed release
  still contains its original three DLLs; no cleanup was performed. All five
  observed Fixture-bound Sidecar processes still execute from the old release,
  so live bridge/Service identity is **not** accepted as new Runtime merely
  because the pointer changed. External request and claim counts remain zero.
- HEAD remains `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, staging is
  empty, and the pre-existing dirty source/configuration state was not
  intentionally changed by this operation. The Verifier's three P2 follow-ups
  remain explicit and are not closed by a successful publish.
- NOT RUN: live bridge or Service reload/reconnect, Unity/MCP actions, Console
  check, Stage C admission, manual Full Rebuild, generation/query/SQLite
  review, representative resources, performance, full regression, failed
  release cleanup, Git stage/commit/push and AIServer Memory/Wiki.
- Next actor: `User/Planner`. Next action: authorize and design one controlled
  transition of the existing Fixture bridge/Service to the new release,
  verify exact live identity and idle admission, then request separate consent
  before the sole manual Project Control Full Rebuild. No such transition or
  index operation is authorized by this Stage B PASS.

## Controlled Live Transition - Closed Editor Check - 2026-09-27

- User authorized the controlled live Runtime transition, then confirmed
  FixtureProject was normally closed. This authorization does not include
  Full Rebuild.
- One bounded process observation found no Fixture-bound Unity Editor,
  Project Service or Worker, and none of the previously observed old-release
  bridges. The sole observed Fixture-bound MCP bridge executes from
  `releases/20260926T152438911Z-32dd85d080f7/win-x64`.
- The existing Service lease allowed an exclusive read-only open; the owner
  descriptor records `leaseState=stopped`. No lock or owner file was deleted
  or rewritten.
- The active Runtime pointer still selects that new release with manifest
  SHA-256 `2b62de4a6b38c3819d82ae043d275eb75fc740ade5da016e9bacb1c74c81d7d3`.
- One read-only `resdb_status` call returned `query_unavailable: The project
  Query Manager is unavailable`. This is consistent with the closed Editor
  and absent Service; it does not establish live Service admission or a
  product failure.
- NOT RUN: process control, Unity launch, Runtime publish/cleanup, index,
  Full Rebuild, build/tests, Git stage/commit/push, AIServer Memory/Wiki.
- Next actor: `User`. Next action: reopen FixtureProject normally and report
  compilation complete, without clicking Full Rebuild. Planner then performs
  a bounded live Service/Runtime identity and idle-admission check. Overall
  TASK-061 operational acceptance remains pending.

## Stage C Runtime Identity And Read-Only Admission - 2026-09-27

- User reopened FixtureProject. One bounded observation confirmed the Unity
  Editor is the FixtureProject process and the Project Service is its child.
  The final owner descriptor binds `leaseState=active`, the expected project
  and instance identities, and the current Service PID to the newly published
  release `releases/20260926T152438911Z-32dd85d080f7/win-x64`. The observed
  MCP bridge uses the same release.
- The Service owner PID changed once during the bounded checks (initial
  startup instance to the final owner instance); both instances used the same
  new immutable release and the final owner descriptor matched the live PID.
  No process was stopped or started by this check.
- Active Runtime pointer and manifest digest remain bound to
  `2b62de4a6b38c3819d82ae043d275eb75fc740ade5da016e9bacb1c74c81d7d3`.
- One read-only `resdb_status` call succeeded: `available=true`,
  `candidate_status=valid_complete`, `freshness=fresh`, 11 assets, 11 edges,
  21 evidence records, and no unavailable reason. Query Manager admission and
  concurrency were within the recorded single-call bounds.
- This establishes live Runtime identity and read-only admission only. It does
  not authorize or imply a Full Rebuild, index submission, database rewrite,
  or query-performance acceptance.
- NOT RUN: Full Rebuild, Index/Worker submission, Runtime cleanup, Unity
  configuration changes, build/tests, Git stage/commit/push, AIServer
  Memory/Wiki, and performance validation.
- Next actor: `User/Planner`. Next action: decide separately whether to
  authorize exactly one manual Project Control `Full Rebuild`. Until that
  decision, do not click the control. Overall TASK-061 remains pending at the
  operational Full Rebuild gate.

## Stage C Manual Run - Bounded Post-Run Observation - 2026-09-27

- User separately authorized one manual Project Control Full Rebuild and
  confirmed the click. Planner did not submit a command, repeat the run, or
  poll. Evidence status: `PARTIAL`; overall gate is not PASS and remains
  `BLOCKED` pending disposition of the observations below.
- The latest external ack records `command=full_rebuild_v1`,
  `disposition=published`, and empty error code/message. The matching
  lifecycle records `origin=external`, `authority=unity_window`, terminal
  `published`, one successful launch, maximum concurrent Workers one, and
  claim retirement eligible. These are persisted receipt assertions, not a
  continuous independent process trace.
- Matching handoff/result/source-epoch receipt agree on job, Worker launch,
  generation and `full_rebuild_coverage_v1`. Internal compatibility identity
  fields still use `fast_full_rebuild_v1` and `fast_full_rebuild_profile_v1`;
  the external command is the intended `full_rebuild_v1`.
- Result is `full_rebuild_result_v2`, `converged`, `published=true`,
  `valid_complete`, processed/total/identity 11/11/11, fact count 21.
  Source Epoch reports one round, two inventory captures, zero observed
  Watcher events and zero dirty paths.
- Actual SHA-256 values match the declared handoff, receipt, result and
  manual-generation database bindings. The manual generation manifest is
  `unity-resdb-external-generation-v2`, staging `external-fact-staging-v6`,
  coverage `full_rebuild_coverage_v1`, database 81,920 bytes. Its actual DB
  SHA-256 is `6aedb7af0d8daa1a9fc82e22c42ddbb833f033bc5867e3721fbe65ca6e5ef8a2`.
- Worker result elapsed is 881 ms; peak working set 57,987,072 bytes
  (about 55.3 MiB). Service job timing is 12,723,559 ticks at 10,000,000 Hz
  (1,272.3559 ms). Service status `elapsed_ms` is not this job's duration.
  Neither measurement establishes representative-project performance.
- Service phase ticks: admission 356,958; manifest 165,181; handoff 231,316;
  Worker wait 11,537,222; terminal convergence 432,882. The receipt marks
  Worker wait `completed=false` and Worker timing `invalid`, reason
  `worker_timing_missing`. Detailed Worker phase timing is not proven.
- Later Service status and active pointer refer to a different generation
  from the manual result. The observed active pointer declares staging
  `external-fact-staging-v5` and coverage `external-source-coverage-v1`, not
  the manual generation's v6/full-rebuild policy. No successor lineage was
  reviewed here; do not assume this is an accepted automatic successor or
  conclude that its query semantics match the manual generation.
- Observed Service status: idle, Worker complete, dirty=false, paused=false,
  last_error empty. External requests/claims and immediate fast/Worker/
  publication staging entries are all zero.
- Stop boundary: the active-policy discrepancy and missing Worker timing
  prevent full acceptance. No additional queries, SQLite checks or successor
  search followed. Current tools do not expose a Unity Console reader; a
  fresh Console baseline/post-run zero count was not established. The prior
  Runtime identity admission does not stand in for that missing evidence.
- NOT RUN: SQLite integrity, Search/Get/Dependencies/References acceptance,
  independent Verifier review, Console check, second rebuild, tests/build,
  private/representative resources, process/configuration changes, runtime
  cleanup, Git stage/commit/push, AIServer Memory/Wiki.
- Next actor: `User/Planner`. Next action: align a bounded read-only review of
  successor coverage continuity and the Worker timing contract. No Coder
  repair, index rerun or broader audit is authorized by this observation.
