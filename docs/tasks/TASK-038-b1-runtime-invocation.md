# TASK-038: Close B1 runtime invocation

## Status

BLOCKED

- Parent task: `TASK-037`
- Active actor: `User/Planner`
- Active writer: `none`
- Trigger: TASK-037 B1 Attempt 3 stopped before planning with
  `command_exit=-2147450749` and sanitized
  `original_error=runtime_invocation_failure`.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a bounded runtime/launcher invocation seam. A
  standard Coder is sufficient for a narrow script or entry-point correction;
  the Verifier uses deep review because the result controls whether a private
  Dataset planning gate can safely reopen.

## Objective

Diagnose and, only if a repository-owned defect is proven, close the runtime
invocation failure that blocked the single authorized TASK-037 B1 planning
command. Establish whether the failure is caused by the host entry point,
launcher/dependency binding, runtime distribution shape, or argument dispatch.

The task must either produce a source-bound narrow repair with focused evidence,
or return a bounded external-runtime/deployment prerequisite. It must not hide
the failure by changing the Dataset plan, weakening route checks, or trying a
different runtime.

## Scope

- Package-owned runtime launch and validation surfaces directly implicated by
  the failed invocation, including the existing `Publish.ps1`,
  `Verify-Distribution.ps1`, `Install-ClientRuntime.ps1`, and their direct
  helper/entry-point code only when the diagnosis proves they are involved.
- The exact Project Service runtime entry/argument dispatch used by TASK-037,
  only if a source-level invocation defect is demonstrated.
- Affected focused tests or a small invocation fixture, if required to prove
  the correction.
- This task card and its immutable Coder/Verifier results.

## Constraints

- Coder is the sole writer; Verifier is read-only and returns one consolidated
  Verdict. Neither role may dispatch another task or interrupt a writer.
- Do not write the selected consumer project path, runtime identity, capture
  ID, Dataset digest, user/machine identity, PID, or raw stderr into tracked
  files or sanitized results. Such operational values remain out of band.
- The selected project/runtime may be supplied out of band. Read only its
  already-installed Runtime pointer/Manifest and bounded launcher metadata if
  needed. Do not discover other projects or runtimes.
- Do not read, enumerate, hash, or open the private Dataset, `Assets`,
  `Packages`, source files, `.meta` files, or any representative resource.
- Do not run the TASK-037 planning command with a Dataset, stream JSONL, publish
  route evidence, run B2, projection, Index, Full Rebuild, Forensic Capture, or
  performance matrices.
- Do not launch, create, close, reconnect, or reconfigure Unity or Unity MCP.
  Do not deploy, activate, replace, or manually copy Runtime files. A required
  external `Publish.ps1`/activation step is a separate User gate and must be
  reported as `BLOCKED`, not performed here.
- Do not query AIServer Memory/Wiki, stage, commit, push, clean protected state,
  or alter FixtureProject generated state.
- Preserve the original TASK-037 failure and do not retry it. First failure in
  this task stops the attempt; no alternate runtime or fallback invocation.

## Non-goals

- No private Dataset or representative-project resource validation.
- No change to route classification, source evidence, projection schemas,
  calibration, timeout policy, or B1/B2 authorization rules.
- No broad runtime republish, Unity integration, MCP work, or release
  regression.

## Acceptance Criteria

- [ ] The invocation failure is classified with bounded evidence as one of:
      host/runtime missing, launcher/dependency binding, entry-point/argument
      dispatch, or external deployment prerequisite.
- [ ] If a repository-owned defect is found, the repair is limited to the
      implicated launch/entry files and preserves the exact planning command
      and fail-closed behavior.
- [ ] The exact runtime entry can perform a no-input argument-dispatch check
      and returns its documented invalid-argument outcome without opening a
      Dataset or project resource.
- [ ] The package-owned distribution check passes for the already-installed
      runtime, or the result records the precise bounded prerequisite that
      prevents it. No manual Runtime edit or activation is used.
- [ ] A stable source snapshot, changed-file list, original error, focused
      evidence/cleanup result, NOT RUN list, and `next_handoff` are recorded.

## Verification

- Read-only distribution check (only against the explicitly supplied existing
  runtime):
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Verify-Distribution.ps1 -RuntimeRoot <runtime-root> -ProjectRoot <project-root>`.
- No-input entry-point check for the exact TASK-037 runtime invocation, with no
  Dataset arguments; expect the documented `invalid_arguments` response rather
  than a host-start failure. Do not pass a private path or stream JSONL.
- If source files change: one locked restore, one serial Release/win-x64
  `--no-restore` build, and one directly affected focused selector only.
- Expected duration: `<=10 minutes`; notify User before any check expected to
  exceed that bound. First failure stops the attempt; no retry.
- Adjacent regression: at most the directly affected runtime/CLI contract
  selector; no full regression.

## Result

Coder appends one immutable Result with the diagnosis, exact changed files (or
`none`), bounded commands/exits, original error, and remaining deployment risk.
Verifier reviews only the stable Result and the invocation/distribution seam;
it does not rerun B1 or read the Dataset. A deployment-only prerequisite is a
`BLOCKED` outcome, not an implementation failure.

## Next

- Actor: `User/Planner`
- Action: decide whether to address the independent compile prerequisite and
  then authorize a fresh bounded build/Verifier review. Do not authorize or run
  TASK-037 B1 or B2 from this task.
- Gate: `TASK-037 B1=BLOCKED`; `TASK-037 B2=BLOCKED/NOT AUTHORIZED`
- Dispatch status: `coder_result_stable_blocked`

### Coder Result - Attempt 1 - 2026-09-18

- Result: `BLOCKED`. Bounded diagnosis identified a repository-owned
  entry-point/argument-dispatch defect, but the required post-change build
  stopped at the first pre-existing compile failure. No retry, alternate
  runtime, or B1 rerun was performed.
- Attempt/run: `TASK-038-CODER-ATTEMPT-1`; branch
  `codex/resdb-development`; HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`.
- Diagnosis: production publish marks `UnityResDB.ProjectService.Poc` as a
  library while the self-contained distribution exposes only
  `UnityResDB.Sidecar.exe`. The TASK-037 plan command existed only in the
  library `Program.Main`; the Sidecar entry did not dispatch it. The existing
  installed runtime had no ProjectService runtimeconfig, direct library
  invocation failed with an entry-point exception, and Sidecar invocation
  returned `Unknown command: projection-route-evidence-plan`. This explains
  the original sanitized `command_exit=-2147450749`
  (`original_error=runtime_invocation_failure`) without opening Dataset or
  project resources.
- Repair: added the public
  `ProjectServiceRuntime.RunProjectionRouteEvidencePlan` bridge and the
  matching Sidecar command/help dispatch. The exact planning command and
  fail-closed `invalid_arguments` handling are preserved.
- `changed_files`:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`;
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/Program.cs`;
  this task card. Source snapshot SHA-256:
  `ProductionProjectService.cs=6902d7fc91a317fda92171ee2e208332180ecd9657ca920f6c0828d022e370c5`;
  `Sidecar/Program.cs=914c9795ba3eb43c5007ac28ddd4005bae4a04d3bd2cb38d98a9a92a0ee0e188`.
  The narrow `git diff --check` passed. No other tracked file was edited by
  this attempt.
- Bounded commands and exits:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Verify-Distribution.ps1`
  -> exit `1`, existing distribution reported
  `Published runtime representative command allowlist is incomplete or expanded`;
  no runtime files were changed.
  `dotnet <existing-runtime>/UnityResDB.ProjectService.Poc.dll projection-route-evidence-plan`
  -> exit `-532462766`, `MissingMethodException: Entry point not found`;
  ` <existing-runtime>/UnityResDB.Sidecar.exe projection-route-evidence-plan`
  -> exit `1`, `ArgumentException: Unknown command`.
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Restore.ps1`
  (locked restore) -> exit `0`.
  `dotnet build Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj --configuration Release --runtime win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBProductionRuntime=true`
  -> exit `1` at first compile failure: `CS0234` for missing
  `DocumentRangeV4CalibrationWorkload` and
  `DocumentRangeV4GeneratedSourceLease` in the existing
  `RebuildProjectionGateContractTests.cs`, followed by `MSB4181`.
- Original error: preserved as sanitized
  `command_exit=-2147450749; original_error=runtime_invocation_failure`;
  no raw stderr, Dataset identity, project path, runtime identity, or user
  identity was written.
- Cleanup/evidence: `cleanup=not_applicable_no_publication`; no Dataset,
  source/meta, Unity/MCP, route evidence, B1/B2, projection, Index, Full
  Rebuild, Publish, activation, or Runtime replacement occurred. Existing
  generated build state was left intact; no staging, commit, push, or cleanup
  operation occurred.
- `NOT RUN`: post-change no-input dispatch (build did not produce a verified
  post-change executable); passing distribution check; focused selector or
  adjacent regression; TASK-037 B1 rerun; B2 and all downstream operations.
- Remaining risk: a fresh package-owned publish/activation is required to
  place the bridge in the selected consumer Runtime, but that deployment gate
  is explicitly outside this task. The unrelated missing provider contract
  types must be resolved before the required build/focused evidence can be
  collected.
- `next_handoff`: owner `User/Planner`; action review the two-file repair and
  separately authorize a fresh Runtime publish/activation plus a new bounded
  no-input dispatch check after the existing compile prerequisite is repaired;
  do not rerun TASK-037 B1 under this attempt. Gate remains
  `TASK-037 B1=BLOCKED`, `B2=BLOCKED/NOT AUTHORIZED`;
  `dispatch_status=coder_result_stable_blocked`.
