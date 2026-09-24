# TASK-053: Runtime side-by-side activation

## Status

DONE

- Parent task: `TASK-052`

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.standard`
- Selection reason: Runtime publication and process-lifecycle changes affect
  package integrity, active-pointer atomicity, and cleanup safety across the
  Unity bridge and Project Service.

## Objective

Allow a project-local Runtime to be published and verified while an older
`unity_resdb` bridge is still running. A publish must not delete or overwrite
the Runtime currently used by a live process. After verification, activation
must atomically select the new immutable Runtime, while old versions remain
available until a separate ownership-safe cleanup pass.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Install-ClientRuntime.ps1`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Start-UnityResDBMcp.ps1`
- Direct publish/install contract tests or task-local validation fixtures
  needed to prove side-by-side activation and deferred cleanup.
- Task-local documentation required to describe the new publish/activation
  boundary.

## Constraints

- Coder is the sole writer; Verifier remains read-only and starts only from a
  stable Coder Result.
- Do not change Fast Full Rebuild, legacy `full_index`, query schemas, Worker
  routing, Source Epoch, or Unity UI behavior.
- Do not require a live bridge or Project Service to be stopped before a new
  Runtime is built and manifest-verified.
- Each published Runtime must use a unique immutable project-local directory;
  the active Runtime directory must never be deleted or overwritten by the
  publish operation.
- `active-runtime.json` remains the single atomic activation pointer. It may
  change only after the complete new distribution and manifest pass existing
  verification.
- Existing bridge/service processes may continue using their loaded Runtime.
  Do not promise in-process assembly hot reload. A new process must resolve the
  active pointer and validate the selected manifest before launch.
- Deferred cleanup may delete only positively owned, inactive Runtime
  directories after process/path ownership and Project Service lease checks
  prove they are unused. If ownership is uncertain, retain the directory.
- Publish failure must leave the prior active pointer and Runtime untouched and
  clean only the new publish staging/failed directory owned by that attempt.
- Do not stop or kill Unity, MCP, Sidecar, Project Service, or unrelated
  processes during source validation.
- Do not deploy Runtime into FixtureProject, restart/reconnect MCP, click Full
  Rebuild, read representative/private resources, or run Unity validation in
  the source task.
- Do not stage, commit, push, or alter unrelated/protected local state.
- Do not query AIServer Memory or Wiki unless explicitly requested.

## Non-goals

- In-process hot reload of .NET assemblies.
- Automatic restart of an existing MCP bridge as part of publishing.
- Runtime garbage collection of directories whose ownership cannot be proven.
- Runtime package version changes, Fast route changes, or performance claims.
- Real Unity/MCP acceptance or another Full Rebuild.

## Acceptance Criteria

- [ ] A publish creates a new unique Runtime directory and never removes or
      overwrites the currently active directory, even when a bridge is live.
- [ ] Manifest generation and distribution verification complete before the
      active pointer changes; a failed publish preserves the previous pointer
      and active files byte-for-byte.
- [ ] Activation atomically updates `active-runtime.json` and a fresh launcher
      resolves and validates the new Runtime, while an already-running bridge
      can continue using its original Runtime.
- [ ] A bounded cleanup operation removes only inactive Runtime directories
      with positive process/path and service-lease ownership evidence; unknown
      or live ownership is retained and reported.
- [ ] The current project-local launcher and publisher reject path traversal,
      reparse points, malformed pointers, and manifest mismatch as before.
- [ ] Focused side-by-side publish/activation/cleanup checks pass with zero
      warnings/errors and preserve the existing Runtime identity contracts.

## Gate Classification

- Functional hard gates: active Runtime deletion/overwrite, non-atomic pointer
  activation, manifest mismatch acceptance, cleanup of live/unknown-owned
  Runtime, or prior-pointer loss on publish failure.
- External prerequisites and scope: no live bridge is required to be stopped
  for source validation; actual FixtureProject activation remains a separately
  authorized operational stage.
- Evidence or operational warnings: old Runtime retention and deferred cleanup
  are expected; no performance or full-package regression claim is made here.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact focused check: add or use one bounded Runtime side-by-side selector
  covering publish with a live old-runtime fixture, atomic activation, failed
  publish preservation, fresh launcher resolution, and ownership-safe cleanup.
- Expected duration: `<= 10 minutes`; stop at the first behavioral failure and
  record `PARTIAL`; do not retry within the same attempt.
- Adjacent regression suite: existing Runtime distribution/install contract
  selector, if present; run at most one named adjacent selector.
- Coder budget: at most one locked restore, one serial Release/win-x64 build,
  one focused selector, and one adjacent selector. No automatic retry.
- Verifier reviews the stable changed files, Result, and named evidence without
  rerunning build/tests unless separately authorized.

## Result

Coder appends changed files, source snapshot, exact commands and exits,
side-by-side fixture counts, pointer/manifest evidence, cleanup ownership
decisions, original errors, NOT RUN scope, remaining risks, and
`next_handoff`. Verifier appends one consolidated read-only Verdict. Preserve
all attempts; task creation and handoff do not require Git commit or push.

## Next

- Actor: `Coder`
- Action: implement and run the bounded source-level side-by-side Runtime
  publication checks. On a stable passing Result, hand off to the read-only
  Verifier automatically under this authorization.
- Gate: no Runtime deployment, bridge restart, Unity operation, or Full Rebuild
  is authorized by the source task.
- Dispatch status: `ready_for_coder_authorization`

## Coder Result - Attempt 1 - 2026-09-22

- Verdict: `PARTIAL`
- Branch: `codex/resdb-development`
- Reviewed HEAD at start: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered changed-file SHA-256 aggregate): `79b7e2d855f79f3bc6e9da691540364861819e5e0aecf0a363c2d2da622fa473`
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Install-ClientRuntime.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Start-UnityResDBMcp.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Cleanup-ClientRuntime.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/ClientAcceptance.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Clean.ps1`
- Implementation summary:
  - Publisher now creates unique `runtime/releases/<id>/...` directories, never removes the active directory, atomically activates only after distribution verification, and removes only the current attempt directory on failure.
  - Installer writes a project-local ownership marker, verifies the generated distribution before pointer activation, and preserves the prior pointer on verification failure.
  - Launcher supports read-only `-ValidateOnly` resolution for bounded contract evidence; normal MCP launch behavior is unchanged.
  - Deferred cleanup retains active, unknown-owned, process-referenced, or non-stopped-service runtimes and removes only positively owned inactive releases.
  - Existing client acceptance and generated cleanup paths now recognize release directories.
- Static validation: PowerShell parser `PASS` for all seven changed scripts after the fixture wrapper correction.
- Focused selector: `Test-RuntimeSideBySide.ps1`, first invocation stopped `PARTIAL` after the first failed-activation scenario emitted the expected synthetic verification error, then the fixture wrapper itself aborted on unsupported `[Convert]::ToHexString` under the available PowerShell/.NET runtime. The wrapper was corrected afterward; selector was not rerun per the no-retry boundary.
- Exact command and exit: `powershell.exe -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`; exit `1` (fixture harness error after first synthetic failure).
- Side-by-side fixture counts: `0/5` completed; failed activation behavior reached but pointer assertion was interrupted by the wrapper error; atomic activation, launcher resolution, live/unknown cleanup, and failed publish cleanup were not completed in this attempt.
- Restore/build: NOT RUN after the focused selector stopped; no locked restore, Release build, or adjacent selector was executed.
- Runtime/Unity/MCP: NOT RUN. No Runtime deployment, bridge restart, Unity, Full Rebuild, or real resource access.
- Cleanup/evidence: focused fixture `finally` removed its owned `.codex-artifacts/runtime-side-by-side/<run>` root; no project Runtime or protected evidence was modified. No Git add/commit/push.
- Original error: `Method invocation failed because [System.Convert] does not contain a method named 'ToHexString'.`
- Remaining risks: the production scripts and deferred cleanup path have not received build/runtime integration evidence; client acceptance flavor migration has only passed parser validation; no claim is made about live process behavior until a new bounded attempt.
- `next_handoff`: owner=`User/Planner`; action=`authorize a new bounded Attempt 2 after reviewing the wrapper failure`; gate=`do not deploy Runtime, restart bridge, or run Unity`; dispatch_status=`awaiting_user_authorization`

## Coder Result - Attempt 2 - 2026-09-22

- Verdict: `PARTIAL`
- Branch: `codex/resdb-development`
- Reviewed HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered six-file SHA-256 aggregate): `ead49bee91f2ecab99e8a52d3ad8ac86e3eea2870c865c2ca63b276bfde6724d`
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Install-ClientRuntime.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Start-UnityResDBMcp.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Cleanup-ClientRuntime.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Test-RuntimeSideBySide.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/ClientAcceptance.ps1`
- Wrapper correction from Attempt 1 is present; PowerShell parser validation passed for all six files. `Clean.ps1` is not part of the stable change set; its temporary line-ending/status noise was not retained as a task change.
- Locked restore: `Restore.ps1 -Offline`, exit `0`; project-local offline feed used, 42 packages available.
- Serial Release/win-x64 build: attempted once with `UnityResDB.Sidecar.Tests.csproj`, exit `1` before compilation. Original error: `NETSDK1047` because the locked restore assets for the test project did not contain the `net10.0/win-x64` target required by the RID build.
- Focused selector: NOT RUN. Adjacent Runtime distribution/install selector: NOT RUN. No retry after the build gate failure.
- Side-by-side fixture counts: `0/5` in this attempt; failed publish pointer preservation, atomic activation, fresh launcher resolution, live/unknown ownership retention, and positive inactive cleanup were not executed after the build gate stopped the attempt.
- Runtime/Unity/MCP: NOT RUN. No Runtime deployment, bridge restart, Unity, Full Rebuild, or real resource access.
- Cleanup/evidence: locked restore generated only project-local validation artifacts; no source/lock drift observed in the scoped status check. No Git add/commit/push. No task-local runtime fixture was left by Attempt 2.
- Remaining risk: the build command must target the restored sidecar RID graph or the locked restore must include the test RID in a future bounded attempt; production side-by-side behavior remains unverified.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize Attempt 3 with a corrected single restore/build target`; gate=`do not deploy Runtime, restart bridge, or run Unity`; dispatch_status=`awaiting_user_authorization`

## Coder Result - Attempt 3 - 2026-09-22

- Verdict: `PARTIAL`
- Branch: `codex/resdb-development`
- Reviewed HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered six-file SHA-256 aggregate): `ead49bee91f2ecab99e8a52d3ad8ac86e3eea2870c865c2ca63b276bfde6724d`
- Restore: reused the previously successful Attempt 2 offline locked restore; no additional restore was run.
- Serial Release/win-x64 build: `UnityResDB.Sidecar.csproj`, exit `0`, 0 warnings, 0 errors, 15.20 seconds.
- Focused selector: `Test-RuntimeSideBySide.ps1`, exit `1`; stopped at the first focused behavioral assertion. Original error: `Cleanup did not report the active runtime retention.`
- Fixture progress: failed activation pointer preservation, atomic activation/old-runtime retention, and fresh launcher `-ValidateOnly` resolution completed before the cleanup report assertion. Cleanup executed the active/live/unknown/inactive cases, but the required active-retention evidence assertion failed; failed-publish cleanup was not reached. Treat the five-fixture gate as `0/5 PASS` for this attempt, not as accepted evidence.
- Adjacent selector: NOT RUN because focused selector failed.
- Cleanup/evidence: focused run `finally` removed its owned `.codex-artifacts/runtime-side-by-side/<run>` root; no Unity, MCP, Runtime deployment, bridge restart, Full Rebuild, real resources, Git add/commit/push, or AIServer query.
- Remaining risk: active-runtime retention reporting/coverage is not yet stable enough to prove ownership-safe cleanup; no Verifier handoff is authorized from this PARTIAL result.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a narrow Attempt 4 limited to deterministic active-retention reporting/cleanup evidence`; gate=`no Runtime deployment, bridge restart, or Unity`; dispatch_status=`awaiting_user_authorization`

## Coder Result - Attempt 4 - 2026-09-22

- Verdict: `PARTIAL`
- Branch: `codex/resdb-development`
- Reviewed HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered six-file SHA-256 aggregate): `0476cdc0e965915153a7204c1848462d98e8e6ab961e22f4f505ff580226f019`
- Narrow repair: corrected PowerShell interpolation in cleanup report values from `$relative:<reason>` to `${relative}:<reason>`; behavior/ownership classification was unchanged. Focused assertions now require exact active, process-reference, unknown-owned, and removed paths.
- Restore: reused the successful offline locked restore; no restore was run.
- Serial Release/win-x64 Sidecar build: exit `0`, 0 warnings, 0 errors, 12.06 seconds.
- Focused selector: `Test-RuntimeSideBySide.ps1`, exit `1`; no retry.
- Fixture result: `4/5 PASS`.
  - atomic activation and old-runtime retention: PASS.
  - fresh launcher active-pointer/manifest resolution: PASS.
  - live process and unknown ownership retention with exact report reasons: PASS.
  - positively owned inactive cleanup with exact removed-path report: PASS.
  - failed publish prior-pointer preservation: pointer preservation reached, but overall fixture FAIL because `Publish.ps1` removed only the `win-x64` child and retained the empty attempt-owned `<release-id>` parent directory.
- Original error: `Failed publish retained its owned release directory.`
- Adjacent selector: NOT RUN after focused failure.
- Cleanup/evidence: focused fixture removed its owned `.codex-artifacts/runtime-side-by-side/<run>` directory; task-local evidence root is empty. No Runtime deployment, bridge restart/reload, Unity/MCP, Full Rebuild, real resources, Git add/commit/push, or AIServer query.
- Remaining risk: failed publication leaves an empty uniquely owned release-id parent; no active Runtime or pointer loss was observed, but the frozen failed-attempt cleanup criterion remains open.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to authorize a narrow Attempt 5 limited to removing the empty current-attempt release parent after failed publish`; gate=`no Runtime deployment, bridge restart, or Unity`; dispatch_status=`awaiting_user_authorization`

## Coder Result - Attempt 5 - 2026-09-22

- Verdict: `PASS`
- Branch: `codex/resdb-development`
- Reviewed HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered six-file SHA-256 aggregate): `e8fc740779a2ecbf0577e52f20009cf8d7348854e1a742c028f42a54da13d8cf`
- Narrow repair: after a failed publish, `Publish.ps1` now checks that the active pointer does not resolve to the current attempt, removes only the current owned Runtime root, then non-recursively removes only exact, non-reparse, empty offline/intermediate and `<release-id>` directories. Unknown, non-empty, active, or malformed-pointer cases are retained fail-closed. No other release is enumerated or deleted.
- Restore: reused the successful offline locked restore; no restore was run.
- Serial Release/win-x64 Sidecar build: exit `0`, 0 warnings, 0 errors, 12.72 seconds.
- Focused selector: `Test-RuntimeSideBySide.ps1`, exit `0`; `5/5 PASS`.
  - failed publish preserves the prior pointer and prior Runtime set, and removes the complete current-attempt release directory: PASS.
  - atomic activation selects a new immutable release while retaining the old Runtime: PASS.
  - fresh launcher validates the active manifest and resolves the new executable: PASS.
  - active, process-referenced, and unknown-owned Runtime retention with exact report reasons: PASS.
  - positively owned inactive Runtime deletion with exact removed-path report: PASS.
- Expected injected errors: two `fixture_distribution_failure` messages came from deliberate failed-verification fixtures and were consumed by their assertions; selector terminal result was `RUNTIME SIDE-BY-SIDE RESULT passed=5 total=5`.
- Adjacent selector: NOT RUN. No independent bounded Runtime distribution/install selector exists; `ClientAcceptance.ps1` requires a deployed Runtime and running Project Service, which is prohibited by this source task.
- Cleanup/evidence: focused fixture removed its owned `.codex-artifacts/runtime-side-by-side/<run>` root; the task-local evidence root is empty. No Runtime deployment, bridge restart/reload, Unity/MCP, Full Rebuild, real resources, Git add/commit/push, or AIServer query.
- Remaining risks: real project activation and process lifetime behavior remain a separately authorized operational stage; no performance or full-package regression claim is made.
- `next_handoff`: owner=`Verifier`; action=`perform read-only frozen-scope review of the six-file snapshot and Attempt 5 evidence`; gate=`no test rerun, deploy, bridge restart, or Unity operation without separate authorization`; dispatch_status=`ready_for_verifier`

## Verifier Result - Attempt 5 frozen review - 2026-09-22

- Verdict: `FAIL`
- Evidence status: `WARNING`
- Review mode: read-only frozen-scope source and immutable Result review; no
  build, selector, deployment, Unity/MCP, bridge, Full Rebuild, Git, or
  AIServer operation was run.
- Recomputed ordered six-file SHA-256 aggregate:
  `e8fc740779a2ecbf0577e52f20009cf8d7348854e1a742c028f42a54da13d8cf`.
  It exactly matches the frozen Attempt 5 snapshot.
- Accepted evidence: the recorded Sidecar Release/win-x64 build is
  `0 warnings / 0 errors`; the recorded focused selector is `5/5 PASS`; the
  changed scripts preserve unique release directories, verify-before-atomic
  activation, prior pointer/runtime preservation on the covered failed
  publish, fresh launcher pointer/manifest resolution, and the covered
  active/process-referenced/unknown retention plus positively owned inactive
  deletion cases. No hot reload, automatic process restart, Fast route, or
  legacy route behavior was added to the reviewed scripts.

### Findings

1. `[P1] Cleanup can delete the selected Runtime when an existing active
   pointer is malformed.` `Cleanup-ClientRuntime.ps1` parses
   `active-runtime.json` and reads only `runtime_directory`; it does not
   validate the pointer schema, required fields, release-relative canonical
   path, manifest identity, or normalized containment. A syntactically valid
   object with a missing, null, differently separated, or otherwise invalid
   `runtime_directory` therefore compares unequal to every enumerated release.
   When the service lease is stopped, process enumeration succeeds, and the
   selected Runtime has a valid ownership marker but no observed process
   command-line reference, line 80 removes it as inactive. This violates the
   frozen requirements that the active Runtime never be deleted and uncertain
   ownership fail closed. The focused fixture covers only a well-formed pointer
   and cannot close this branch.
2. `[P1] Deferred cleanup does not reject reparse-point release candidates.`
   `Cleanup-ClientRuntime.ps1` recursively enumerates release directories,
   accepts marker content as positive ownership, and calls recursive
   `Remove-Item` without checking the candidate or its path ancestry for a
   reparse point. The launcher and installer have explicit reparse rejection,
   but cleanup does not. A reparse-backed candidate is uncertain ownership and
   must be retained or rejected; it cannot satisfy the frozen positive-ownership
   deletion gate. The focused fixture contains no reparse candidate.

### NOT RUN

- Restore, build, focused selector, adjacent selector, other suites, or full
  regression.
- Runtime publish/deploy/cleanup against a real project, Unity, Unity MCP,
  bridge reload/restart, Project Service, Full Rebuild, or resource access.
- Git status/diff/stage/commit/push and AIServer Memory/Wiki.

### Remaining Risk

- The Runtime distribution/install adjacent selector is `NOT RUN`. This is a
  reasonable deferred operational risk rather than an independent failure:
  the only identified client acceptance path requires a deployed Runtime and
  running Project Service, both explicitly prohibited by this source task.
- Attempt 5 retains no separate persistent focused transcript/evidence file;
  the append-only Coder Result and exact source snapshot are the available
  frozen evidence. The Verifier did not independently reproduce the recorded
  build or `5/5` execution.
- Real project activation, live old-process continuity, and eventual cleanup
  remain separately authorized operational acceptance after the two cleanup
  safety findings close.

### Next handoff

- owner: `User/Planner`
- action: decide whether to authorize one narrow repair attempt limited to
  strict active-pointer validation/canonical resolution, reparse-safe cleanup,
  and deterministic fixtures for both fail-closed branches.
- gate: do not deploy Runtime, restart/reload the bridge, start Unity, or run a
  Full Rebuild under this failed source review.
- dispatch_status: `awaiting_user_authorization`

## Coder Result - Attempt 6 findings repair - 2026-09-22

- Verdict: `PASS`
- Branch: `codex/resdb-development`
- Reviewed HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- Source snapshot (ordered six-file SHA-256 aggregate): `89ec49c4a590bf766dd6ee4f54d86f8f5678f7852fe0783542a07d4e95c735f4`
- Repair scope:
  - cleanup now accepts an active pointer only after exact required fields, schema/server/RID/manifest identity, canonical `releases/<id>/(offline-validation/)?win-x64` containment, non-reparse ancestry, manifest SHA-256, and manifest identity validation succeed;
  - missing, malformed, partial, noncanonical, escaping, mismatched, or reparse-backed pointer state sets `active_pointer_valid=false` and retains every safely enumerated candidate with `active-pointer-invalid`;
  - release enumeration is fixed-depth rather than recursive; release-id, optional intermediate, distribution, manifest, and ownership marker reparse points are rejected before traversal/classification, retained, and reported without following their target.
- Restore: reused the successful offline locked restore; no restore was run.
- Serial Release/win-x64 Sidecar build: exit `0`, 0 warnings, 0 errors, 15.01 seconds.
- Focused selector: `Test-RuntimeSideBySide.ps1`, exit `0`; `7/7 PASS`.
  - original five side-by-side publish/activation/launcher/retention/cleanup fixtures: PASS.
  - malformed/partial active pointer retained all candidates, removed none, and reported `active-pointer-invalid`: PASS.
  - release-id junction was retained and reported `reparse-or-unknown`; its target ownership file remained intact: PASS.
- Expected injected errors: two `fixture_distribution_failure` messages belong to deliberate failed-verification cases; selector terminal result was `RUNTIME SIDE-BY-SIDE RESULT passed=7 total=7`.
- Adjacent selector: NOT RUN; no independent bounded non-deployment Runtime distribution/install selector exists.
- Cleanup/evidence: focused fixture removed its owned `.codex-artifacts/runtime-side-by-side/<run>` root; task-local root is empty. No Runtime deployment, bridge reload/restart, Unity/MCP, Full Rebuild, real resources, Git add/commit/push, or AIServer query.
- Remaining risk: real project activation and live process continuity remain a separately authorized operational stage; this finding repair does not claim full-package regression or performance coverage.
- `next_handoff`: owner=`Verifier`; action=`perform finding-only read-only review of the two Attempt 5 P1 findings and adjacent original five fixtures`; gate=`no rerun, deploy, bridge restart, or Unity operation without separate authorization`; dispatch_status=`ready_for_verifier`

## Verifier Result - Attempt 6 finding-only recheck - 2026-09-22

- Verdict: `PASS`
- Evidence status: `COMPLETE` for the two frozen Attempt 5 findings.
- Review mode: finding-only, read-only source and immutable Result review. No
  restore, build, selector, deployment, Unity/MCP, bridge, Full Rebuild, Git,
  or AIServer operation was run.
- Recomputed ordered six-file SHA-256 aggregate:
  `89ec49c4a590bf766dd6ee4f54d86f8f5678f7852fe0783542a07d4e95c735f4`.
  It exactly matches the frozen Attempt 6 snapshot.
- Accepted Coder evidence: Sidecar Release/win-x64 build `0 warnings / 0
  errors`; focused selector `7/7 PASS`; the original five fixtures remain
  passing and the two deterministic finding fixtures pass.

### Finding disposition

1. Attempt 5 P1, malformed active pointer can permit active Runtime deletion:
   `CLOSED`. Cleanup accepts the pointer only after exact pointer fields,
   schema, server version, RID, manifest identity, lowercase SHA-256,
   canonical contained `releases/<id>/(offline-validation/)?win-x64` path,
   non-reparse ancestry, manifest hash, exact manifest fields, and manifest
   identity pass. Any missing, partial, malformed, noncanonical, escaping,
   mismatched, or reparse-backed state leaves `active_pointer_valid=false`;
   every safely enumerated distribution is then retained with
   `active-pointer-invalid` before ownership or deletion logic. The new
   partial-pointer fixture asserts all candidates remain and `removed` is
   empty.
2. Attempt 5 P1, cleanup can follow/delete a reparse-backed candidate:
   `CLOSED`. Enumeration is fixed-depth. The releases root, release-id,
   optional offline intermediate, distribution, active manifest, and ownership
   marker are checked for reparse state before classification or deletion.
   Reparse/uncertain candidates are retained and reported. The junction
   fixture asserts the release junction remains and its external target
   ownership file is untouched.
- New findings: none within the authorized finding-only scope.

### NOT RUN

- Restore, build, focused or adjacent selector rerun, other suites, or full
  regression.
- Real Runtime publish/deploy/cleanup, Unity, Unity MCP, bridge reload/restart,
  Project Service, Full Rebuild, or resource access.
- Git operations and AIServer Memory/Wiki.

### Remaining risk

- Real project activation and continuity of an already-running old bridge are
  still a separately authorized operational acceptance stage.
- The adjacent deployed Runtime/client acceptance remains deferred because it
  requires a deployed Runtime and running Project Service; this does not
  reopen either repaired finding.
- The Verifier did not independently reproduce the recorded build or `7/7`
  selector execution.

### Next handoff

- owner: `Planner/User`
- action: accept the source-level PASS and decide whether to authorize the
  supported operational publish/deploy and project-local activation check.
- gate: deployment, bridge reload/restart, Unity, and Full Rebuild still
  require their separate operational authorization.
- dispatch_status: `ready_for_operational_decision`

## Operational Acceptance - side-by-side publish - 2026-09-22

- Verdict: `PASS`; evidence status: `COMPLETE` for the authorized project-local
  publish, atomic activation, and old-bridge continuity boundary.
- Pre-publish active Runtime was `sidecar-c4/win-x64`; its active-pointer
  SHA-256 was `6b9b70f7cf89af28b3445435530db8702524bbb26f1058e1343ac9024d6d9fbe`.
  Four existing `mcp-bridge` processes were running from that directory.
- The supported command ran exactly once and exited `0`:
  `Publish.ps1 -ProjectRoot <FixtureProject>`.
- The publisher created and activated the new immutable Runtime
  `releases/20260922T092812736Z-196b490f201d/win-x64` without deleting or
  replacing the old active directory.
- The new manifest SHA-256 is
  `0e31d49514f5b116f044ab6c5bfd788b587781914b7e99e3b493ea997182d763`.
  The active pointer matches that digest. All `245/245` manifest entries exist
  and match declared length and SHA-256; mismatch count is zero.
- The installed launcher `-ValidateOnly` resolved the new active Runtime and
  exited `0` without launching a new bridge.
- All four pre-existing bridge processes remained live from
  `sidecar-c4/win-x64` after publication. The old directory remained present;
  no bridge, service, Unity process, or unrelated process was stopped.
- `NOT RUN`: bridge reload/restart onto the new Runtime, Unity, Unity MCP,
  Project Service acceptance, Full Rebuild, representative/private resources,
  old-Runtime cleanup, Git operations, or AIServer queries.
- `next_handoff`: owner=`User`; action=`reload/restart the existing
  unity_resdb entry once so a fresh bridge resolves the new active Runtime,
  then notify Planner for one read-only bridge identity/admission check`;
  gate=`do not clean sidecar-c4 and do not start Full Rebuild until the fresh
  bridge is proven on the new release`; dispatch_status=`awaiting_bridge_reload`.

Completed: real project-local side-by-side Runtime publish and atomic
activation while old bridges remained live.
Next actor: User
Next action: reload/restart `unity_resdb` once, then request the bounded
read-only admission check.

## Operational Acceptance - bridge reload and admission - 2026-09-24

- Verdict: `PASS`; evidence status: `COMPLETE` for fresh bridge resolution and
  read-only Project Service admission.
- A new Codex session loaded the project-scoped `unity_resdb` registration and
  performed one bounded `resdb_status` call after the user reopened and
  connected `FixtureProject`.
- The active pointer resolved to
  `releases/20260922T092812736Z-196b490f201d/win-x64` with manifest SHA-256
  `0e31d49514f5b116f044ab6c5bfd788b587781914b7e99e3b493ea997182d763`.
- Running `mcp-bridge` processes resolved from that new release; the retained
  `sidecar-c4` directory was not cleaned or modified.
- `resdb_status`: `available=true`, `freshness=fresh`,
  `candidate_status=valid_complete`, 11 assets, 21 facts,
  `unavailable_reason=null`; Query Manager active connection and database call
  counts were both 1 with queue depth 0.
- No Unity tests, Full Rebuild, resource reads, Runtime cleanup, or Git
  operations were performed in this acceptance check.

Completed: TASK-053 source, publish, activation, bridge reload, and bounded
read-only admission checks are complete.
Next actor: Planner/User
Next action: use the newly admitted Runtime for a separately authorized
operation; keep `sidecar-c4` until an ownership-safe cleanup task is approved.
