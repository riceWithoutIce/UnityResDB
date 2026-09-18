# TASK-039: Repair production build prerequisite

## Status

DONE

- Parent task: `TASK-038`
- Active actor: `User/Planner`
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is a bounded compile-boundary repair, but the result controls production Runtime distribution and must be reviewed for validation-Harness leakage.

## Objective

Resolve the production Release build prerequisite exposed by TASK-038 without
shipping validation-Harness code in the production Runtime. The current
ProjectService build compiles `RebuildProjectionGateContractTests.cs` in a
production configuration even though its generated four-parser fixture uses
types supplied only by `UnityResDB.UnityYamlProvider.Harness`; the Harness
project is intentionally referenced only for validation builds. Separate or
condition the validation-only fixture dependency while preserving the
production projection executor and the focused validation fixtures.

The result must make the TASK-038 Sidecar bridge buildable, without changing
the exact command, route policy, projection schema, or fail-closed behavior.

## Scope

- The ProjectService production/validation compile boundary and the directly
  coupled projection executor/fixture files, including:
  `UnityResDB.ProjectService.Poc.csproj`,
  `RebuildProjectionGateContractTests.cs`,
  `RebuildProjectionExecution.cs`, and a narrowly named shared or validation
  file if the separation requires one.
- Direct project-file or conditional-compilation adjustments required to keep
  `UnityResDB.UnityYamlProvider.Harness` available to validation only.
- TASK-038's existing changes in `ProductionProjectService.cs` and Sidecar
  `Program.cs` are baseline and must be preserved, not rewritten.
- The task card and immutable Coder/Verifier results.

## Constraints

- Coder is the sole writer; Verifier is read-only and must review a stable
  Coder Result. Neither role may dispatch another task or interrupt a writer.
- Do not add the Provider Harness as a production project reference, runtime
  assembly, deps entry, or published artifact. Preserve the existing
  `Verify-Distribution.ps1` no-Harness boundary.
- Do not alter production route selection, parser behavior, projection/report
  schema, calibration values, cancellation/fail-closed rules, or TASK-038
  argument dispatch. Do not weaken or remove focused fixture assertions.
- Preserve all unrelated dirty/protected worktree state. Do not reset, clean,
  stage, commit, or push. Coder may recommend a later commit only.
- Do not launch, create, close, reconnect, or reconfigure Unity or Unity MCP;
  do not deploy or activate a Runtime. If a required Runtime artifact is
  unavailable, report the deployment prerequisite instead of creating one.
- Do not read private Dataset data, consumer-project `Assets`/`Packages`,
  source or `.meta` content, representative resources, or external projects.
  Reading the package-owned source files listed in Scope is authorized and
  limited to this compile-boundary diagnosis. Do not query AIServer Memory/Wiki.
- Keep this task bounded to the first compile prerequisite. No TASK-037 B1/B2
  rerun, route-evidence planning, projection execution, Index, Full Rebuild,
  performance matrix, or full regression.

## Non-goals

- Publishing, installing, activating, or replacing the consumer Runtime.
- Re-running the private Dataset planning gate or any representative capture.
- Refactoring Provider production code or moving validation calibration into the
  production assembly merely to satisfy compilation.
- Fixing unrelated TASK-033/034/037 findings or changing roadmap/workflow
  documents.

## Acceptance Criteria

- [x] A production `Release/win-x64` build of the TASK-038 Sidecar path reaches
      exit 0 with zero warnings and zero errors after the locked restore.
- [x] The production compile/dependency output contains no reference to
      `UnityResDB.UnityYamlProvider.Harness`, and the existing distribution
      no-Harness invariants remain applicable.
- [x] The validation configuration still compiles the generated four-parser
      fixture path and retains the existing focused projection assertions; no
      fixture is silently excluded or weakened.
- [x] The TASK-038 two-file bridge remains source-identical in behavior and its
      no-input/invalid-argument dispatch is not rerun or broadened here.

## Verification

- Recompute the task source snapshot and inspect the exact changed-file list.
- Run one pinned locked restore using the existing ProjectService validation
  lock inputs.
- Run one serial `Release/win-x64 --no-restore` production Sidecar build with
  `ResDBProductionRuntime=true`, `-maxcpucount:1`, and shared compilation
  disabled. Stop on the first failure; do not retry.
- If the production build passes, run at most one directly affected focused
  validation selector for the projection-gate fixtures, or record why a
  selector cannot be run without expanding scope. Do not run a full suite.
- Expected duration: `<=10 minutes`; notify User before any check expected to
  exceed that bound. Any build, source-drift, dependency-boundary, evidence,
  cleanup, or timeout failure yields `PARTIAL` and stops the attempt.
- Unity/MCP, Runtime deployment, private resources, B1/B2, and Full Rebuild
  remain `NOT RUN`.

## Result

Coder appends one immutable Result with the diagnosis, exact changed files,
source snapshot, restore/build/selector exits, production dependency-boundary
evidence, original errors, cleanup, and remaining risks. A read-only Verifier
returns one consolidated Verdict limited to this compile/distribution seam;
earlier TASK-038 evidence remains immutable.

## Next

- Actor: `User/Planner`
- Action: record the compile, publish-shaped distribution, and validation gates
  as complete; any Runtime install/activation or consumer integration must be
  a separately scoped task and authorization.
- Gate: `TASK-038=BLOCKED` until this prerequisite and a later Runtime
  publish/activation check are complete; `TASK-037 B1=BLOCKED`,
  `TASK-037 B2=BLOCKED/NOT AUTHORIZED`
- Dispatch status: `closed_with_follow_up`

### Verifier Verdict - Attempt 3 - 2026-09-18

- Verdict: `PARTIAL` overall; the narrow publish-shaped distribution gate is
  `PASS` and may be closed.
- PASS: one self-contained `win-x64` Sidecar publish exited `0`; the exact
  output was checked once by `Verify-Distribution.ps1` with exit `0`. The
  output contains `244` files, one Sidecar executable, zero Harness artifacts
  or deps references, the expected `.NETCore.App/10.0.8` runtime shape, and
  SQLite `3.53.3` evidence. Source identity and TASK-038 baseline identity
  remain unchanged.
- NOT RUN / remaining gate: validation configuration build and
  `focused-rebuild-projection-gate` selector; Runtime install, activation, or
  consumer integration; locked restore rerun; Unity/MCP; Dataset; TASK-037;
  Index, Full Rebuild, and unrelated suites.
- No evidence supports claiming validation selector success or consumer
  Runtime usability. Earlier Attempt 1/2 failures remain immutable history.
- `next_handoff`: owner `User/Planner`; action decide whether to create a
  separate bounded validation-build/selector attempt, followed only by an
  explicitly authorized Runtime install/activation gate.

### Verifier Verdict - Attempt 4 - 2026-09-18

- Verdict: `PASS` for the validation-configuration gate; the consolidated
  TASK-039 status is now `DONE` with follow-up gates explicitly not run.
- Evidence: one pinned validation restore, one serial
  `ResDBValidationHarness=true` Release build, and one
  `focused-rebuild-projection-gate` selector all exited `0`; build warnings
  and errors were `0`, focused fixtures were `3/3`, source/repository identity
  and the nine-lock aggregate matched independent recomputation, and cleanup
  removed the owned run root.
- Static boundary review confirms the four-parser Harness fixture, lease, and
  cleanup assertions remain conditioned on `RESDB_PROVIDER_VALIDATION_HARNESS`
  while the production publish from Attempt 3 remains Harness-free.
- NOT RUN: Runtime install/activation/replacement, consumer integration,
  Unity/MCP, private Dataset, TASK-037 B1/B2, projection execution, Index,
  Full Rebuild, performance/full regression, commit, and push.
- `next_handoff`: owner `User/Planner`; action create a separate task and
  obtain explicit authorization before Runtime installation/activation or
  consumer integration. Do not reopen TASK-039 for those operations.

### Verifier Verdict - Attempt 2 - 2026-09-18

- Verdict: `PARTIAL`.
- PASS: Sidecar Release build recorded exit `0` with `0` warnings/errors;
  output contains the expected Sidecar executable, deps, and runtimeconfig,
  with `0` Harness files; deps contains no Provider Harness library and only
  production assemblies. TASK-038 baseline hashes remain unchanged.
- PASS: the corrected nine-lock aggregate
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9` is
  reproducible from the current sorted lock records. The earlier aggregate
  discrepancy is closed for this attempt.
- P1: `Verify-Distribution.ps1` was run against a build-only,
  framework-dependent output. Its first check failed because
  `runtimeOptions.includedFrameworks` is absent; the script expects the
  self-contained publish shape. No publish or retry was authorized, so the
  authoritative Runtime distribution gate remains unproven.
- P2: validation build and `focused-rebuild-projection-gate` selector were not
  run; they remain a separate authorization gate.
- FOLLOW-UP: Attempt 2 reused Attempt 1's locked restore assets rather than
  rerunning restore; unchanged source/lock identity and the reproducible
  aggregate support inheritance, but a fresh restore remains open if the next
  publish-shaped attempt requires it.
- NOT RUN: publish/install/activation, validation build/selector, Unity/MCP,
  private Dataset, B1/B2, projection execution, Index, Full Rebuild, and
  unrelated suites.
- `next_handoff`: owner `User/Planner`; action separately authorize a
  publish-shaped Runtime distribution verification, then authorize validation
  compilation/selector; preserve temporary trees and protected state.

### Verifier Verdict - Attempt 1 - 2026-09-18

- Verdict: `PARTIAL`.
- P1: the recorded successful build targets only
  `UnityResDB.ProjectService.Poc.csproj` and produces a library. No
  `UnityResDB.Sidecar.csproj` Release build, Sidecar deps/runtimeconfig, or
  `Verify-Distribution.ps1` evidence was produced, so the required production
  distribution gate remains unproven.
- P2: the recorded nine-lock aggregate
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`
  disagrees with the current canonical lock projection/cache-ready digest
  `5cbb919...`; this identity must be resolved before relying on the evidence.
- P2: validation compilation and the focused projection selector were not run;
  static inspection confirms the Harness-only fixture references remain
  guarded and no assertions were removed or weakened.
- PASS checks: source snapshot matches the Coder Result; production deps/output
  contain no Provider Harness; TASK-038 baseline bridge hashes remain intact;
  the initial `NETSDK1004` wrapper-path classification is consistent.
- NOT RUN: Sidecar build/publish, distribution verification, validation build or
  selector, Unity/MCP, Runtime deployment, Dataset, B1/B2, projection,
  Index, Full Rebuild, and unrelated suites.
- `next_handoff`: owner `User/Planner`; action authorize a fresh bounded
  Sidecar Release build with no-Harness distribution checks, then separately
  authorize validation compilation/selector; preserve both temporary trees and
  all dirty/protected state.

### Coder Result - Attempt 1 - 2026-09-18

- Status: `PARTIAL`.
- Diagnosis: the production ProjectService graph already conditions its direct
  Harness ProjectReference, but `RebuildProjectionGateContractTests.cs` still
  referenced the validation-only generated four-Parser matrix and source lease
  unconditionally. That made the production compile boundary depend on
  `UnityResDB.UnityYamlProvider.Harness`. The repair places those references,
  generated workload construction, and lease-release assertions behind
  `RESDB_PROVIDER_VALIDATION_HARNESS`. The production branch rejects a
  large-YAML synthetic calibration request with the existing fail-closed
  contract style instead of pretending the validation fixture is available.
- `changed_files`:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`
  - `docs/tasks/TASK-039-production-build-prereq.md`
  TASK-038 changes in `ProductionProjectService.cs` and Sidecar `Program.cs`
  were preserved. All other dirty/protected paths were left untouched.
- Source snapshot after the repair:
  `b83265d35ce2f48dce8293d847fe9b8ed50c39912bbca071c57c4c96cfc2b6c2`.
  Repaired source file SHA-256:
  `2a49a2a81acd7e64bc9b34d40d353560499889c9106800b77a8dfbc16a5a2e5d`.
  `git diff --check` passed for the repaired source.
- Locked restore: `PASS`, exit `0`. One validation lock restore used the
  existing ProjectService lock inputs and completed without lock drift.
  Run: `task039-coder-20260918`. The 9-lock aggregate SHA-256 was
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- First attempted build command: exit `1`, original error
  `NETSDK1004` because the shell wrapper resolved the artifact root relative
  to the `project-service-poc` child directory, so it did not point at the
  locked restore assets. This was a command-path setup failure, not a source
  compiler diagnostic; the corrected command was then run once against the
  same restore run.
- Correct production build: `dotnet build
  src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj
  --configuration Release --runtime win-x64 --no-restore --no-incremental
  --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false
  -p:UseSharedCompilation=false -p:ResDBProductionRuntime=true` -> exit `0`,
  `0` warnings, `0` errors, 11.74 seconds.
- Production dependency boundary evidence: the generated production
  `UnityResDB.ProjectService.Poc.deps.json` has no `Harness` hit; the
  production output directory contains only ProjectService, FactAggregator,
  StableReader, and UnityYamlProvider.Poc assemblies, with no Harness artifact.
  The restore assets retain one validation-only Harness library entry because
  the required locked restore was intentionally performed with
  `ResDBValidationHarness=true`; that metadata is not present in the
  production target/deps graph or output artifact.
- Validation fixture preservation: the original generated four-Parser matrix,
  `DocumentRangeV4GeneratedSourceLease`, contract identity assertion, and
  cleanup assertions remain under `RESDB_PROVIDER_VALIDATION_HARNESS`; no
  fixture assertion was removed or weakened in the validation branch.
- Focused selector: `NOT RUN`. Running
  `focused-rebuild-projection-gate` would require a second validation build
  after the production build, which would expand the task's one-build
  verification boundary. No full suite was run.
- `NOT RUN`: Unity/MCP, Runtime deployment or activation, private Dataset or
  consumer Assets/Packages, B1/B2, projection execution, Index, Full Rebuild,
  publish/deploy, and all unrelated suites.
- Cleanup/evidence: no source, FixtureProject, Library/ResDB, staging, Git
  index, commit, or push cleanup was performed. The corrected restore/build
  run remained under the repository-owned validation artifact root. The
  malformed first wrapper left its exact temporary tree at
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/.codex-artifacts`;
  its cleanup command was policy-blocked, so it remains explicitly retained
  for follow-up cleanup without touching other dirty/protected state.
- Remaining risks: the validation selector still needs an independently
  authorized validation build/run; production runtime publication/activation
  remains outside this task; the initial wrapper path mistake means this
  attempt is recorded `PARTIAL` despite the corrected production build
  passing.
- `next_handoff=resdb.verifier.deep`; Verifier is read-only and limited to
  this compile/dependency seam.

### Coder Result - Attempt 2 - 2026-09-18

- Status: `PARTIAL`.
- Run: `task039-coder-attempt2-20260918`.
- Scope outcome: no production source or TASK-038 bridge behavior was changed
  in Attempt 2. The existing locked Sidecar restore assets were reused with
  the correct repository-owned `FixtureProject/Library/ResDB/artifacts/online`
  root.
- `changed_files`:
  - `docs/tasks/TASK-039-production-build-prereq.md` (this immutable Result
    append only).
- Source snapshot before this append:
  `b83265d35ce2f48dce8293d847fe9b8ed50c39912bbca071c57c4c96cfc2b6c2`.
  The repaired `RebuildProjectionGateContractTests.cs` SHA-256 remains
  `2a49a2a81acd7e64bc9b34d40d353560499889c9106800b77a8dfbc16a5a2e5d`.
- Canonical nine-lock evidence was independently recomputed from the frozen
  relative-path + NUL + digest records in sorted order. The nine file digests
  were unchanged and the aggregate SHA-256 is
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
  This corrects the prior Verifier note that cited an unavailable
  `5cbb919...` cache-ready value; no such cache-ready record exists in the
  current workspace.
- Production Sidecar build: `dotnet build
  src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj --configuration Release
  --runtime win-x64 --no-restore --no-incremental --disable-build-servers
  -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false
  -p:ResDBProductionRuntime=true`, with `RESDB_ARTIFACTS_ROOT` set to the
  existing `FixtureProject/Library/ResDB/artifacts/online` root -> exit `0`,
  `0` warnings, `0` errors, approximately `28.355` seconds. The production
  output is `artifacts/online/bin/UnityResDB.Sidecar/Release/net10.0/win-x64`.
- Production dependency/output boundary: the generated Sidecar
  `UnityResDB.Sidecar.deps.json` contains no
  `UnityResDB.UnityYamlProvider.Harness`; the output contains `244` files,
  `0` `*Harness*` files, and the expected Sidecar executable, deps, and
  runtimeconfig files. The Sidecar assets list has `0` Harness libraries and
  the four production ProjectService/StableReader/Provider/Aggregator
  libraries only.
- `Verify-Distribution.ps1` against that exact build output: exit `1` on the
  first check. Original error: `The property 'includedFrameworks' cannot be
  found on this object. Verify that the property exists.` The build output's
  runtimeconfig is framework-dependent build metadata rather than the
  self-contained publish shape expected by this verifier. Per the one-check
  boundary, no retry or publish was attempted.
- Validation build and `focused-rebuild-projection-gate` selector:
  `NOT RUN` (separate authorization required; no validation build/selector was
  executed in this Attempt 2).
- `NOT RUN`: locked restore rerun, Publish, Runtime deployment/installation/
  activation, Unity/MCP, private Dataset or consumer Assets/Packages, B1/B2,
  projection execution, Index, Full Rebuild, and unrelated suites.
- Cleanup/evidence: no source, FixtureProject, Library/ResDB, staging, Git
  index, commit, or push cleanup was performed. The existing online build
  output and Attempt 1 temporary tree were preserved exactly for review.
- Remaining risk: the production compile and no-Harness deps/output scan pass,
  but the authoritative self-contained distribution verifier remains
  unproven because the authorized build-only artifact is not publish-shaped;
  Runtime publication/activation and validation compilation remain outside
  this Attempt 2.
- `next_handoff=resdb.verifier.deep`; Verifier is read-only and limited to
  this compile/dependency/distribution seam.

### Coder Result - Attempt 3 - 2026-09-18

- Status: `PASS` for the explicitly authorized publish-shaped Runtime
  distribution check; validation compilation/selector and Runtime
  installation/activation remain separate gates.
- Run: `task039-coder-attempt3-20260918`.
- Scope outcome: reused the existing locked restore assets and performed one
  self-contained `win-x64` publish directly with `dotnet`; `Publish.ps1` was
  not invoked, no restore was repeated, and no Runtime install, activation,
  replacement, Unity, or MCP action was performed.
- `changed_files`:
  - `docs/tasks/TASK-039-production-build-prereq.md` (this immutable Result
    append only).
- Source snapshot before this append remains
  `b83265d35ce2f48dce8293d847fe9b8ed50c39912bbca071c57c4c96cfc2b6c2`.
  Repaired `RebuildProjectionGateContractTests.cs` SHA-256 remains
  `2a49a2a81acd7e64bc9b34d40d353560499889c9106800b77a8dfbc16a5a2e5d`.
  Existing TASK-038 bridge files were not modified.
- Publish command (single controlled invocation, exit `0`):
  `dotnet publish src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj
  --configuration Release --runtime win-x64 --self-contained true
  --no-restore --output
  FixtureProject/Library/ResDB/artifacts/online/runtime/sidecar-c4/win-x64-attempt3
  -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishAot=false
  -p:PublishReadyToRun=false -p:ResDBProductionRuntime=true
  -p:ResDBArtifactsRoot=FixtureProject/Library/ResDB/artifacts/online`.
- Exact publish output:
  `FixtureProject/Library/ResDB/artifacts/online/runtime/sidecar-c4/win-x64-attempt3`.
  Output contains `244` files, exactly one `UnityResDB.Sidecar.exe`, and
  zero `*Harness*` files. Key artifact SHA-256 values:
  `UnityResDB.Sidecar.exe=6a3cf4aa10a38f97ab1bf1bd2c9b3f2b2cd7e91e2a4f18e5baef3e9465bb5af7`,
  `UnityResDB.Sidecar.deps.json=b54ef2482607f186c0acc35786cf71b26ecba4a7a30ad6e176f92aceda525a39`,
  `UnityResDB.Sidecar.runtimeconfig.json=b53385ea0b0a01ae581acdc079c2ae4903f827c08fd0ea9307dc2ecc4951e956`.
- Distribution boundary evidence: `Verify-Distribution.ps1` found no Harness
  files and no Harness dependency text in `UnityResDB.Sidecar.deps.json`; the
  runtime config declares `Microsoft.NETCore.App/10.0.8`; required production
  assemblies, licenses, native runtime files, and exactly one executable entry
  point are present. Native verification reported SQLite `3.53.3` with
  `e_sqlite3.dll` SHA-256
  `b7385d722c83fb52142a00477a726723745916d22a555711ee89834c1111fb2e`.
- Verify command (one invocation against the exact publish output, exit `0`):
  `Verify-Distribution.ps1 -RuntimeRoot
  FixtureProject/Library/ResDB/artifacts/online/runtime/sidecar-c4/win-x64-attempt3
  -ProjectRoot FixtureProject`.
- Original errors: `none` for Attempt 3. No retry was performed after either
  the publish or verification result.
- Cleanup/evidence: no source, FixtureProject, `Library/ResDB`, staging, Git
  index, commit, push, or deletion cleanup was performed. The new publish
  output and all pre-existing temporary/dirty/protected state were retained.
- `NOT RUN`: locked restore rerun, validation build, validation selector,
  Runtime installation/activation/replacement, Unity/MCP, private Dataset or
  consumer Assets/Packages, TASK-037 B1/B2, projection execution, Index, Full
  Rebuild, performance matrix, and unrelated suites.
- Remaining risks: validation configuration compilation/selector remains
  separately unauthorized; Runtime activation and consumer integration remain
  unproven; prior Attempt 1/2 failures remain immutable historical evidence.
- `next_handoff=resdb.verifier.deep`; Verifier is read-only and limited to
  the compile/distribution seam.

### Coder Result - Attempt 4 - 2026-09-18

- Status: `PASS` for the authorized validation-configuration gate. This result
  is immutable; earlier Attempt 1/2/3 results remain unchanged.
- Run/source snapshot: `task039-coder-attempt4-20260918`; the single runner
  evidence record reports `source_snapshot_sha256=b83265d35ce2f48dce8293d847fe9b8ed50c39912bbca071c57c4c96cfc2b6c2`,
  repository identity `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  elapsed `38157 ms`, and `cleanup_outcome=removed`.
- `changed_files`: `docs/tasks/TASK-039-production-build-prereq.md` (this
  append only). No production source, TASK-038 bridge, FixtureProject,
  Library/ResDB, staging, or Git index state was edited by Attempt 4.
- Single command surface:
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-gate
  -RunId task039-coder-attempt4-20260918 -HardTimeoutSeconds 300`.
  The runner performed one existing-lock validation restore, one serial
  `Release/win-x64 --no-restore` build with
  `ResDBValidationHarness=true`, `-maxcpucount:1`,
  `-p:BuildInParallel=false`, and `-p:UseSharedCompilation=false`, then the
  one requested selector. Restore exit `0`; build exit `0` with `0` warnings
  and `0` errors; selector exit `0`.
- Validation evidence: Harness-only generated four-parser fixture references
  compiled into the validation assembly, and focused projection-gate output
  was `Focused rebuild projection gate fixtures: 3/3`. No fixture was
  excluded or weakened. The runner result has `original_error=none` and
  retained log tail `Focused rebuild projection gate fixtures: 3/3`.
- Lock/source integrity: the nine existing validation lock digests remained
  unchanged; recomputed aggregate is
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- Production dependency boundary: Attempt 4 intentionally built the
  validation configuration and therefore includes the Harness fixture graph;
  it did not alter production output. The no-Harness production Sidecar
  publish/dependency evidence from immutable Attempt 3 remains the applicable
  production boundary (`244` files, `0` Harness files/deps references).
- Original errors: `none`; no retry or second restore/build/selector was run.
- `NOT RUN`: Runtime publish/install/activation/replacement, Unity/MCP, private
  Dataset or consumer Assets/Packages, TASK-037 B1/B2, projection execution,
  Index, Full Rebuild, performance matrix, full regression, commit, and push.
- Remaining risks: Runtime activation/consumer integration remains unproven;
  TASK-038 stays blocked pending that separate gate. This result proves only
  the validation compile and focused projection-gate fixtures.
- `next_handoff=resdb.verifier.deep`; Verifier remains read-only and bounded
  to this compile/dependency/selector seam.
