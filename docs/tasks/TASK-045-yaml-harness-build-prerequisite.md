# TASK-045: YAML Harness build prerequisite

## Status

DONE

- Parent task: `TASK-044`
- Final actor: `resdb.verifier.deep`
- Final writer: `planner`

## Objective

Restore the declared build dependency required by
`UnityResDB.UnityYamlProvider.Harness` so the bounded TASK-044 validation build
can compile. Keep this task limited to the build graph; do not change Worker
terminal-convergence behavior or runtime semantics.

## Scope

- Inspect the Harness compile errors against its current project references.
- Add only the missing direct project dependency needed for the existing
  Stable Reader types used by the Harness.
- Run one bounded locked restore when required and one serial Release/win-x64
  `--no-restore` validation-harness build.
- If the build passes, run `focused-worker-terminal-convergence` once and the
  adjacent `focused-lifecycle` selector once.

## Constraints

- Do not redesign or move Harness source and do not weaken compile/test gates.
- Do not modify TASK-044 production implementation or fixture assertions.
- Do not start Unity, Unity MCP, Unity CLI, Project Service, Worker, Index, or
  Full Rebuild.
- Do not touch or clean TASK-043 live claim, staging, processes, runtime, or
  evidence.
- Stop on the first build or selector failure; no automatic retry.
- Do not stage, commit, or push.

## Acceptance Criteria

- [ ] The Harness build graph directly declares every project whose types it
      compiles against; no dependence on transitive project-reference behavior.
- [ ] Serial Release/win-x64 validation-harness build completes with zero
      errors.
- [ ] `focused-worker-terminal-convergence` completes all six fixtures.
- [ ] `focused-lifecycle` passes without adjacent regression.
- [ ] TASK-043 live state and all external projects remain untouched.

## Verification

- At most one locked restore if required.
- At most one serial Release/win-x64 `--no-restore` build with
  `ResDBValidationHarness=true`.
- Only after a successful build, run each named focused selector once with a
  600-second hard timeout.
- Append an immutable Coder Result with exact changed files, commands, exit
  codes, test counts, original error, NOT RUN scope, and next handoff.

## Next

- Actor: Planner
- Action: record PASS/DONE and decide separately whether to authorize TASK-044
  frozen-scope Verifier review.
- Gate: TASK-045 frozen scope accepted; TASK-044 review remains separate.
- Dispatch status: `ready_for_planner`

## Coder Result - 2026-09-18 (attempt-1, restore-blocked)

- `changed_files`: `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/UnityResDB.UnityYamlProvider.Harness.csproj` plus this append-only Result.
- `implementation`: added the single missing direct `ProjectReference` from `UnityResDB.UnityYamlProvider.Harness` to `UnityResDB.StableReader.Poc`. Stable Reader already declares `InternalsVisibleTo` for the Harness. No C# source, TASK-044 production logic, fixture assertion, or runtime semantic was changed.
- `source_snapshot`: Harness project SHA-256 `6EE4F9702CA14BCF05D6E40484EBA78BCAD62F0789AF1538CECED3E5AD0FEFA3`; existing validation lock SHA-256 `14DB38F2377370CD86DE449409FABDE6E0194141AD72AC56CCCC9DE9F246C868`; existing Fact Aggregator lock SHA-256 `B51840FAE635D5C18D01EE3C50467E204EE8D12965452C564D1AA02C734BBAAD`.
- `commands`:
  - one required locked restore, because the project graph changed and `project-service-poc/obj/project.assets.json` was absent -> exit `1`.
- `original_error`: `NU1004`: the project reference dependency for `unityresdb.unityyamlprovider.harness` changed, so the package lock file is inconsistent with project dependencies and locked-mode restore cannot continue. The same boundary was reported for `UnityResDB.ProjectService.Poc.csproj` and `UnityResDB.FactAggregator.Poc.csproj`; the tool suggested disabling locked mode or using `--force-evaluate` to update lock files. No retry or lock update was authorized or performed.
- `build`: `NOT RUN`; stopped on the restore failure.
- `test_count`: `focused-worker-terminal-convergence` `0/6` NOT RUN; `focused-lifecycle` NOT RUN.
- `NOT RUN`: serial Release/win-x64 build, all selectors, Unity/MCP/CLI/BatchMode/Project Service/Worker/Full Rebuild, TASK-043 live-state operations, and Verifier review.
- `risk`: the minimal direct dependency is present but the validation lock graph has not been regenerated, so TASK-045 acceptance and TASK-044 compilation remain unverified.
- `next_handoff`: Planner must decide whether to authorize a separately bounded lock-file regeneration/update for the affected validation dependency graph. Verifier admission remains deferred. `dispatch_status: pending_manual_relay`.

## Coder Result - 2026-09-18 (attempt-2, validation-complete)

- `attempt`: `2`; lock regeneration was separately authorized after Attempt 1's `NU1004`. Scope remained limited to the direct Stable Reader project dependency graph.
- `changed_files`:
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/UnityResDB.UnityYamlProvider.Harness.csproj`
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/packages.validation.lock.json`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.validation.lock.json`
  - this append-only TASK-045 Result
- `implementation`: the Harness `.csproj` directly references `UnityResDB.StableReader.Poc`; regenerated validation lock graph records the Harness -> StableReader project edge and preserves existing pinned package versions. No unrelated project, package version, C# source, TASK-044 production logic, or fixture assertion was changed.
- `source_snapshot`:
  - Harness project SHA-256 `6EE4F9702CA14BCF05D6E40484EBA78BCAD62F0789AF1538CECED3E5AD0FEFA3`
  - Harness lock SHA-256 `BB4D1E4519C35E3E97175DAA957803808CEC09F28F4EB88312D0D9CC62E71792`
  - Project Service validation lock SHA-256 `5B9AB057BEE02E482D5E8113DC541FAF145228C6F605B5A7F66B8FF53CB35C11`
  - Fact Aggregator validation lock SHA-256 `3A887488E22B4BB1AC839BE79B07BB13AAF37E176C15D72C3C839E1EBAEF5317`
- `commands`:
  - supported lock regeneration: `dotnet restore ...ProjectService.Poc.csproj --runtime win-x64 --configfile ...NuGet.config --force-evaluate -p:RestoreLockedMode=false -p:ResDBValidationHarness=true -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= -p:UseSharedCompilation=false` -> exit `0`.
  - serial Release/win-x64 validation-harness build with `--no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ResDBValidationHarness=true` -> exit `0`, 0 warnings, 0 errors.
  - built assembly `focused-worker-terminal-convergence --project-root .\FixtureProject --run-id 20260918T221500045Z` -> exit `0`, `6/6`.
  - built assembly `focused-lifecycle --project-root .\FixtureProject --run-id 20260918T221500046Z` -> exit `0`, `9/9`.
- `test_count`: Worker terminal convergence `6/6`; adjacent lifecycle `9/9`.
- `original_error`: Attempt 1's `NU1004` was resolved by the authorized force-evaluate lock regeneration; no build or selector error occurred in Attempt 2.
- `NOT RUN`: Unity, Unity MCP, Unity CLI, BatchMode, Project Service host, Worker, Index, Full Rebuild, TASK-043 live-state operations, performance rerun, and Verifier review.
- `risks`: this is deterministic validation-harness evidence only; no real-resource, live process, Unity, or TASK-043 acceptance was claimed. Lock regeneration used the repository's pinned SDK/config and was limited to the affected ProjectReference graph.
- `next_handoff`: `resdb.verifier.deep` for read-only review of TASK-045 dependency repair and TASK-044 focused evidence. `dispatch_status: handoff_ready`.

## Verifier Result - 2026-09-18 (attempt-2, frozen-scope review)

- `verifier`: `resdb.verifier.deep`
- `verdict`: `PASS`
- `reviewed_branch`: `codex/resdb-development`
- `reviewed_head`: `b5931230c11314bf40dbee836357443042f08651`
- `staging`: empty (per Coder Result; existing unrelated worktree changes preserved)
- `scope`: PASS. The Harness project directly references
  `UnityResDB.StableReader.Poc`; the affected Harness, Project Service, and
  Fact Aggregator lock graphs parse successfully and contain the expected
  Stable Reader project edge. The referenced project path resolves. No
  TASK-044 implementation, fixture assertion, schema, or runtime behavior was
  changed within this task's declared scope.
- `source_binding`: Coder-reported SHA-256 values were checked for the four
  declared files: Harness project `6EE4F9702CA14BCF05D6E40484EBA78BCAD62F0789AF1538CECED3E5AD0FEFAF3`,
  Harness lock `BB4D1E4519C35E3E97175DAA957803808CEC09F28F4EB88312D0D9CC62E71792`,
  Project Service validation lock `5B9AB057BEE02E482D5E8113DC541FAF145228C6F605B5A7F66B8FF53CB35C11`,
  and Fact Aggregator validation lock
  `3A887488E22B4BB1AC839BE79B07BB13AAF37E176C15D72C3C839E1EBAEF5317`.
- `static_checks`: JSON parsing PASS for all three lock files; project-reference
  path resolution PASS; scoped `git diff --check` PASS (Git emitted only the
  existing CRLF normalization warning for the project file).
- `validation_evidence`: accepted from the immutable Coder Result: one
  authorized force-evaluate lock regeneration exit `0`; one serial
  Release/win-x64 `--no-restore` validation-harness build exit `0` with
  0 warnings/errors; `focused-worker-terminal-convergence` exit `0`, `6/6`;
  adjacent `focused-lifecycle` exit `0`, `9/9`.
- `findings`: none in the frozen build-graph scope. The prior Attempt 1
  `NU1004` restore failure is resolved by the explicitly authorized lock
  regeneration and is retained as historical evidence.
- `NOT RUN`: Verifier did not rerun restore, build, or selectors; no Unity,
  Unity MCP/CLI, Project Service, Worker, Index, Full Rebuild, runtime
  deployment, real-resource/performance validation, or TASK-043 live-state
  operation was performed. Current process observations were read-only only.
- `remaining_risks`: this PASS proves the deterministic validation-harness
  build prerequisite and the named focused suites only. It does not prove
  production Worker convergence, live runtime behavior, real-resource
  handling, or TASK-043 acceptance. The Coder Result is a bounded report, not
  a complete command transcript.
- `next_handoff`: `owner=Planner`; `action=record TASK-045 PASS/DONE and
  decide whether to authorize the separately scoped TASK-044 verifier review`;
  `gate=TASK-045 frozen scope accepted`; `dispatch_status=ready_for_planner`.
