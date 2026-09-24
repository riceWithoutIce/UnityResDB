# TASK-049: Validation Harness RID lock prerequisite

## Status

DONE

- Parent task: `TASK-048`
- Final actor: `Planner` / `User`
- Final writer: `planner`
- Final actor: `resdb.verifier.standard`
- Final writer: `planner`
- Review attempt: `locked-verification-1`
- Prerequisite: `TASK-050` `PASS`

## Execution Profiles

- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: this is a bounded validation-toolchain lock update, not a
  production behavior or Full Rebuild implementation change.

## Objective

Restore the locked validation path required by TASK-048. The Project Service
validation runner restores with the `win-x64` runtime and includes
`UnityResDB.UnityYamlProvider.Harness`, but the Harness lock currently has no
matching `net10.0/win-x64` target and fails before build with `NU1004`.

Use the package-owned restore path to regenerate the Harness lock graph so the
validation harness can participate in the existing locked `win-x64` build.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json`
- The package-owned Provider restore entry point and its lock/evidence output.
- One subsequent locked restore verification through the Project Service
  validation runner, if the initial lock regeneration succeeds.
- Append-only Coder and read-only Verifier results.

## Constraints

- Use the supported package-owned restore path; do not hand-author dependency
  entries or package versions.
- Preserve the existing `net10.0` graph, pinned versions, project references,
  and ordinary Provider/dedicated runtime lock separation from TASK-047.
- Do not modify C# source, project files, restore scripts, production behavior,
  runtime files, TASK-048 source changes, or any task history except this card.
- Do not start Unity, Unity MCP, Runtime, Project Service, Worker, Index,
  Dataset capture, or Full Rebuild.
- Stop on the first restore or lock-drift failure. No automatic retry.
- Do not stage, commit, or push.
- Preserve the pre-existing dirty worktree and TASK-048's uncommitted source
  changes; do not clean or revert unrelated files.

## Acceptance Criteria

- [ ] Harness lock contains the required `net10.0/win-x64` target for the
      existing locked validation invocation.
- [ ] Existing `net10.0` graph and all pinned package versions remain stable.
- [ ] One package-owned initial lock regeneration exits `0`.
- [ ] One subsequent locked restore exits `0` and does not drift any protected
      lock graph.
- [ ] No files outside the Harness lock and this append-only task result are
      changed by this task.

## Verification

- Run the package-owned Provider `Restore.ps1 -Initial` once for the Harness
  lock context.
- Inspect exact target and package-version changes.
- Run the Project Service validation runner's locked restore once; do not run
  its build or focused selector under this prerequisite unless explicitly
  added by Planner after the restore gate passes.
- Expected duration: `<=10 minutes`.

## Result

Coder and Verifier append immutable results with exact lock digests, commands,
exit codes, original errors, cleanup/evidence state, NOT RUN scope, and
`next_handoff`. Existing TASK-047 and TASK-048 results remain unchanged.

### Coder Result - Attempt 1 - 2026-09-19

- Verdict: `PARTIAL` (initial restore exited `0`, but the generated Harness
  lock remained without the required RID target; the single locked verification
  then stopped on the first `NU1004`).
- Run id: `task049-coder-20260919T121500`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Source snapshot SHA-256: `87531c905ca931622fef4767fbd9afadce1cfdb83f534261370f15ccfc2b3096`.
- Commands and exit codes:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1 -Initial` -> exit `0`.
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1 -RunId task049-coder-20260919T121500` -> exit `1`.
- Lock evidence:
  - Harness lock SHA-256 before/after initial restore:
    `56e8ec334fb66bdcdc4d0742f568662311b897a6fe4ae81ebb416c4c9054eb76`.
    Parsed lock `dependencies` keys after restore: `net10.0` only; no
    `net10.0/win-x64` target. Existing `net10.0` package graph remained
    `YamlDotNet 18.1.0` with the existing project edges.
  - Protected validation lock digests after the attempt remained unchanged:
    Project Service `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
    Project Service validation `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
    Fact Aggregator runtime `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
    Fact Aggregator validation `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
    Provider `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38`,
    Stable Reader Harness `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
    Stable Reader `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- Original error: `NU1004`: Harness project runtime identifier is `win-x64`
  while its lock file has no runtime identifier; locked restore cannot
  continue until the lock graph is regenerated for that RID.
- Evidence and cleanup: `.codex-artifacts/unityresdb-validation/evidence/project-service/task049-coder-20260919T121500/result.json`; runner status `failure`, `cleanup_outcome=removed`, `cleanup_error=none`; no owned run was retained.
- Changed-file boundary: only the pre-existing Harness lock working-tree
  state and this append-only task result are attributable to TASK-049; no
  C# source, csproj, script, other lock, staging, commit, or push action was
  performed. The pre-existing dirty worktree was preserved.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service host,
  Worker, Index, Dataset capture, Full Rebuild, and performance validation:
  `NOT RUN`.
- `next_handoff`: owner=`Planner/User`; action=`authorize a new bounded
  attempt with a package-owned restore invocation that explicitly supplies the
  Harness win-x64 restore context, then repeat one locked verification`;
  gate=`TASK-048 build and focused selector remain blocked until a RID-bearing
  Harness lock and passing locked restore are accepted`;
  dispatch_status=`blocked_on_TASK-049`.

## Next

- Actor: `Planner` / `User`
- Action: authorize one bounded TASK-049 locked verification using the accepted
  RID-bearing Harness lock; do not resume TASK-048 until TASK-049 verification
  passes.
- Gate: TASK-048 build and focused selector remain blocked until a RID-bearing
  Harness lock and passing locked restore are accepted.
- Dispatch status: `ready_for_planner`

### Coder Result - Attempt 2 - 2026-09-21 - PARTIAL/BLOCKED

- Verdict: `PARTIAL` / `BLOCKED`. The package-owned Provider restore was
  invoked once with an explicit `win-x64` runtime context. It exited `1` on
  the first restore error (`NU1100`), so the Project Service locked restore
  verification was not run.
- Attempt: `2`.
- Run id: `task049-coder-20260921T014403Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Source snapshot SHA-256: `87531c905ca931622fef4767fbd9afadce1cfdb83f534261370f15ccfc2b3096` (same source snapshot as Attempt 1; no source, project, or script edits).
- Commands and exit codes:
  - `pwsh -NoLogo -NoProfile -NonInteractive -Command '<Provider.Common Initialize-ProviderToolchain + Invoke-ProviderDotNet restore Harness.csproj --runtime win-x64 --configfile Provider/NuGet.config --force-evaluate -p:RestoreLockedMode=false -p:RestoreFallbackFolders= -p:RestoreAdditionalProjectFallbackFolders= -p:ProviderArtifactsRoot=...>'` -> exit `1`.
  - Project Service locked restore: `NOT RUN` (first restore failure stop rule).
- Original error: `NU1100`: the Provider package-source mapping did not
  consider `nuget.org` for the runtime packs
  `Microsoft.NETCore.App.Runtime.win-x64 10.0.8`,
  `Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.8`, and
  `Microsoft.AspNetCore.App.Runtime.win-x64 10.0.8`; restore then threw
  `dotnet failed with exit code 1.`
- Lock evidence:
  - Harness lock before restore SHA-256:
    `56e8ec334fb66bdcdc4d0742f568662311b897a6fe4ae81ebb416c4c9054eb76`;
    after the failed restore: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`.
  - After the invocation, Harness `dependencies` targets are
    `net10.0` and `net10.0/win-x64`; the existing `net10.0` package graph
    remains `unityresdb.stablereader.poc`, `unityresdb.unityyamlprovider.poc`,
    and `YamlDotNet 18.1.0` with the existing project edges.
  - The same restore transiently added an empty `net10.0/win-x64` target to
    the ordinary Provider lock, an out-of-scope lock drift. It was restored
    to its pre-attempt CRLF/no-final-newline content and SHA-256
    `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`.
  - Other protected validation lock digests remained unchanged:
    Project Service `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
    Project Service validation `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
    Fact Aggregator runtime `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
    Fact Aggregator validation `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
    Stable Reader Harness `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
    Stable Reader `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- Evidence and cleanup: no Project Service validation workspace/run was
  allocated, so no Attempt 2 `result.json` exists and no validation cleanup
  was applicable. Provider toolchain output remained under its package-owned
  project-local generated path. No staging, commit, or push was performed;
  all pre-existing dirty worktree changes were preserved.
- Changed-file boundary: Harness lock target generation is attributable to
  this attempt; the transient ordinary Provider lock drift was detected and
  restored before handoff. No C# source, csproj, production script, TASK-048
  source, other lock, or task history besides this append-only result was
  changed by the attempt.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service host,
  Worker, Index, Dataset capture, Full Rebuild, and performance validation:
  `NOT RUN`.
- `next_handoff`: owner=`Planner/User`; action=`review the preserved
  NU1100/package-source-mapping failure and decide whether to authorize a new
  bounded repair that keeps the Provider restore context and runtime-pack
  sources in scope`; gate=`TASK-048 build and focused selector remain blocked
  because the required locked Project Service restore was not verified`;
  dispatch_status=`blocked_on_TASK-049`.

### Coder Result - Attempt 3 - 2026-09-21 - PASS/READY FOR VERIFICATION

- Verdict: `PASS` / `READY FOR VERIFICATION`. The one authorized package-owned
  Project Service locked restore completed successfully against the accepted
  RID-bearing Harness lock. No initial restore or lock regeneration was run.
- Attempt: `3`.
- Run id: `task049-coder-20260921T044115516Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Source snapshot SHA-256:
  `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`.
- Preflight: Harness lock targets were exactly `net10.0` and
  `net10.0/win-x64`; Harness lock SHA-256 was
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`.
  The accepted TASK-050 source mapping and RID lock were used without edits.
- Command and exit code:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1 -RunId task049-coder-20260921T044115516Z`
    -> exit `0` (`dotnet restore` completed; runner reported the owned run was
    removed).
- Canonical evidence and cleanup:
  - Evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/task049-coder-20260921T044115516Z/result.json`.
  - Evidence SHA-256:
    `f68f8df87d6c4c941bcb34ac5e3bb5bb605ebd8b3b0b420d634412030c9e8210`.
  - Evidence fields: schema `unity-resdb-validation-evidence-v1`, status
    `success`, command identity `project-service-locked-restore`, elapsed
    `8140` ms, original error `none`, cleanup outcome `removed`, cleanup error
    `none`; source snapshot matches the preflight digest.
  - Exact owned run path was absent after completion; no run residue or
    reparse-point residue was observed.
- Protected lock evidence after restore (all unchanged and matching accepted
  TASK-050 cache-ready digests): Project Service
  `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
  Project Service validation
  `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
  Fact Aggregator runtime
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
  Fact Aggregator validation
  `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
  Harness `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`,
  ordinary Provider
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38`,
  Stable Reader Harness
  `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
  and Stable Reader
  `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- Changed-file boundary: no C# source, csproj, script, lock, mapping, or
  production behavior was changed. Runner-owned canonical evidence was
  generated and the owned run was removed; pre-existing dirty worktree state
  was preserved. No staging, commit, or push was performed.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service host,
  Worker, Index, Dataset capture, Full Rebuild, and performance validation:
  `NOT RUN`.
- `next_handoff`: owner=`Verifier`; action=`perform one read-only verification
  of the frozen TASK-049 locked-restore result, canonical evidence, cleanup,
  Harness RID targets, source digest, and protected lock digests without
  rerunning restore`; gate=`TASK-049 locked restore passed; TASK-048 remains
  separately gated pending Verifier verdict`; dispatch_status=`ready_for_verifier`.

## Verifier Result - locked-verification-1 (2026-09-21, frozen-scope read-only review)

- `verifier`: `resdb.verifier.standard`
- `verdict`: `PASS`
- `reviewed_head`: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- `reviewed_source_snapshot_sha256`: `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`; the
  repository source-digest function recomputed the same value.
- `frozen_inputs`: TASK-049 Coder Attempt 1 and Attempt 2 remain immutable;
  TASK-050 frozen Verifier `PASS` was reviewed, including its canonical
  evidence SHA-256 `db40f2f22dad5e71c4f831f9d877a101a47f29f7a50330fe494a2a5251947874`;
  latest TASK-049 Coder Attempt 3 evidence was reviewed without rerunning it.
- `harness_rid_lock`: `PASS`. Harness `packages.lock.json` contains exactly
  `net10.0` and `net10.0/win-x64`; SHA-256 is
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`.
- `provider_lock_separation`: `PASS`. Ordinary Provider lock remains
  `net10.0` only with SHA-256
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`;
  the RID child lock is isolated at the package-local generated artifact
  path `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1/artifacts/UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json`,
  has `net10.0` and `net10.0/win-x64`, and has SHA-256
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`.
- `protected_locks`: `PASS`. All nine current protected lock SHA-256 values
  exactly equal the immutable `cache-ready.json` record: Project Service
  `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
  Project Service validation
  `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
  Fact Aggregator runtime
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
  Fact Aggregator validation
  `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
  Harness `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`,
  ordinary Provider `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`,
  Stable Reader Harness
  `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
  and Stable Reader
  `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- `service_evidence`: `PASS`. Canonical evidence
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task049-coder-20260921T044115516Z/result.json`
  has SHA-256
  `f68f8df87d6c4c941bcb34ac5e3bb5bb605ebd8b3b0b420d634412030c9e8210`;
  exact schema `unity-resdb-validation-evidence-v1`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  suite `project-service`, matching run id and source digest, status
  `success`, command identity `project-service-locked-restore`, elapsed
  `8140` ms, `original_error=none`, `cleanup_outcome=removed`, and
  `cleanup_error=none`.
- `source_and_cache_isolation`: `PASS`. TASK-050's accepted `NuGet.config`
  has only `nuget.org` and exactly the `YamlDotNet` plus three required
  `win-x64` runtime-pack patterns; Provider assets use the project-local
  `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1/toolchain/packages`
  cache and Project Service assets use
  `.codex-artifacts/unityresdb-validation/cache/nuget-packages`.
- `owned_run_cleanup`: `PASS`. The exact owned run path
  `.codex-artifacts/unityresdb-validation/runs/project-service/task049-coder-20260921T044115516Z`
  is absent and no reparse-point residue is present.
- `changed_file_boundary`: `PASS`. Reviewed evidence attributes no C#,
  project, script, lock, mapping, or production-behavior change to TASK-049
  Attempt 3; pre-existing dirty worktree state remains preserved. No staging,
  commit, or push was performed by the Coder or this Verifier.
- `NOT RUN`: no restore, build, focused selector/test, Unity, Unity MCP,
  Runtime, Project Service host, Worker, Index, Dataset capture, Full Rebuild,
  or performance validation was invoked by this Verifier.
- `remaining_risks`: this PASS is limited to the frozen validation-toolchain
  lock, evidence schema/status/source binding, protected-lock equality,
  source/cache isolation, and cleanup contract. Runtime behavior,
  build/test correctness, Unity/MCP integration, and Full Rebuild acceptance
  remain unverified.
- `next_handoff`: owner=`Planner`; action=`record TASK-049 locked-verification-1
  PASS and decide separately whether to advance TASK-048`; gate=`TASK-049
  locked restore is accepted; TASK-048 build and focused selector remain
  separately gated`; dispatch_status=`ready_for_planner`.
