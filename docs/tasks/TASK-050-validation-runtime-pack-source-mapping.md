# TASK-050: Validation runtime-pack source mapping

## Status

DONE

- Parent task: `TASK-049`
- Final actor: `resdb.verifier.standard`
- Final writer: `planner`
- Review attempt: `Attempt 4`

## Execution Profiles

- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: this is a bounded validation-toolchain restore repair,
  isolated from production runtime and Full Rebuild behavior.

## Objective

Allow the package-owned validation restore to resolve the `win-x64` runtime
packs required by the Harness RID lock. TASK-049 Attempt 2 generated the
required `net10.0/win-x64` lock target but stopped with `NU1100` because the
current NuGet package-source mapping excludes the runtime-pack packages.

## Scope

- The package-owned NuGet configuration and the smallest supporting restore
  helper boundary required to admit the three `win-x64` runtime-pack IDs:
  `Microsoft.NETCore.App.Runtime.win-x64`,
  `Microsoft.WindowsDesktop.App.Runtime.win-x64`, and
  `Microsoft.AspNetCore.App.Runtime.win-x64`.
- One package-owned explicit Harness `win-x64` initial restore.
- One subsequent Project Service locked restore verification.
- Append-only Coder and read-only Verifier results.

## Constraints

- Preserve package source pinning, offline/local package behavior, package
  versions, ordinary Provider lock separation, and project-local cache
  isolation.
- Do not add an unreviewed feed, credentials, user-level NuGet configuration,
  or broad source wildcard. The mapping must be explicit and limited to the
  required runtime-pack IDs or their exact supported package family.
- Do not modify C# source, csproj, production behavior, Runtime files,
  TASK-048 source changes, or prior task history except append-only results.
- Do not run build, focused tests, Unity, Unity MCP, Runtime, Project Service
  host, Worker, Index, Dataset capture, or Full Rebuild.
- Stop on the first restore, lock-drift, source-isolation, evidence, cleanup,
  or timeout failure. No automatic retry.
- Do not stage, commit, or push.
- Preserve all existing dirty worktree and generated evidence state.

## Acceptance Criteria

- [ ] The source mapping admits only the required `win-x64` runtime-pack
      packages through the supported package source.
- [ ] Existing package pinning, source restrictions, and project-local cache
      isolation remain intact.
- [ ] Explicit Harness `win-x64` initial restore exits `0` and preserves the
      RID-bearing Harness lock.
- [ ] One Project Service locked restore exits `0` with no protected lock drift.
- [ ] No files outside the explicitly approved NuGet configuration/helper,
      Harness lock, and append-only task result are changed.

## Verification

- Inspect the exact NuGet source mapping before and after the change.
- Run the explicit Harness RID restore once.
- Run the Project Service locked restore once.
- Verify all protected lock digests, package sources, and cache paths.
- Expected duration: `<=10 minutes`.

## Result

Coder and Verifier append immutable results with exact changed files, source
mapping, commands, exit codes, lock digests, original errors, cleanup/evidence,
NOT RUN scope, and `next_handoff`. TASK-049 Attempt 1/2 remain immutable.

## Next

- Actor: `Planner` / `User`
- Action: record TASK-050 PASS and resume the separately gated TASK-049
  locked verification; do not rerun TASK-050 restore under this task.
- Gate: TASK-050 frozen scope is accepted. TASK-049 and TASK-048 proceed only
  under their own authorization and acceptance rules.
- Dispatch status: `ready_for_planner`

### Coder Result - Attempt 1 - 2026-09-21 - PARTIAL/BLOCKED

- Verdict: `PARTIAL` / `BLOCKED`. The package-owned source mapping was
  narrowed to the three required runtime-pack IDs and the Provider helper
  isolated the RID-propagated Provider child lock under package-owned
  artifacts. The one initial restore exited `0` and passed its source/cache
  assertions, but the resulting Harness lock had only `net10.0`; the required
  `net10.0/win-x64` target was absent. Stop-on-first-lock-failure therefore
  prevented the Project Service locked restore.
- Attempt: `1`.
- Run id: `task050-coder-20260921T024138Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Changed files attributable to this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/NuGet.config`
    (added only exact `Microsoft.NETCore.App.Runtime.win-x64`,
    `Microsoft.WindowsDesktop.App.Runtime.win-x64`, and
    `Microsoft.AspNetCore.App.Runtime.win-x64` patterns under the existing
    `nuget.org` source).
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1`
    (initial restore writes the RID-propagated Provider child lock to the
    package-owned artifacts path, preserving the ordinary Provider lock).
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json`
    (restore output; no RID target after the failed acceptance check).
  Pre-existing dirty files, including the Harness `.csproj`, remain
  unowned and were not edited by this attempt.
- Source mapping before/after:
  - Before: `nuget.org` -> `YamlDotNet` only.
  - After: `nuget.org` -> `YamlDotNet` plus exactly the three runtime-pack IDs
    above; no wildcard, feed, credential, or user-level configuration added.
- Commands and exit codes:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1 -Initial`
    -> exit `0` (8.5 seconds; package source/cache isolation assertions
    passed). This helper invocation did not pass `--runtime win-x64`, and its
    generated lock therefore failed the RID-bearing acceptance criterion.
  - Project Service locked restore -> `NOT RUN` (first lock acceptance
    failure stop rule).
- Lock evidence (SHA-256):
  - Harness lock before `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`;
    after `56e8ec334fb66bdcdc4d0742f568662311b897a6fe4ae81ebb416c4c9054eb76`.
    Parsed `dependencies`/assets target: `net10.0` only; runtime identifier
    empty; no `net10.0/win-x64` target.
  - Ordinary Provider lock remained
    `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`.
  - Protected validation locks remained unchanged: Project Service
    `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
    Project Service validation
    `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
    Fact Aggregator runtime
    `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
    Fact Aggregator validation
    `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
    Stable Reader Harness
    `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
    Stable Reader `80b6f89181a249bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- Evidence and cleanup: Provider restore artifacts/assets remain under the
  project-local `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1`
  boundary; the generated child lock was isolated there. No Project Service
  validation workspace/run was allocated, so no Service `result.json` or
  cleanup was applicable. No staging, commit, or push was performed.
- Original failure: no NuGet error (restore exit `0`); acceptance failure was
  the missing RID target caused by the helper command omitting
  `--runtime win-x64`.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service host,
  Worker, Index, Dataset capture, Full Rebuild, and performance validation:
  `NOT RUN`.
- `next_handoff`: owner=`Planner/User`; action=`review this immutable
  lock-acceptance failure and authorize a new bounded attempt whose
  package-owned Harness initial restore explicitly supplies --runtime
  win-x64`; gate=`TASK-049` locked verification and `TASK-048` Attempt 2
  remain blocked; dispatch_status=`blocked_on_TASK-050`.

### Coder Result - Attempt 2 - 2026-09-21 - PARTIAL/BLOCKED

- Verdict: `PARTIAL` / `BLOCKED`. The package-owned Harness initial RID
  restore exited `0`, produced the required `net10.0/win-x64` target, and
  preserved source/cache isolation, the isolated Provider child lock, and the
  ordinary Provider lock. The one Project Service locked restore also
  completed its restore, lock-digest, cache-isolation, and source-drift gates,
  but the enclosing evidence/cleanup command then exited `1` before
  `Complete-ValidationWorkspaceRun` because its log-summary expression
  accessed a nonexistent `.Count` property. The first finalization failure
  stopped the attempt; the restore was not retried and cleanup was not
  automatically retried.
- Attempt: `2`.
- Run id: `task050-coder-20260921T031150Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Changed files attributable to this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1`
    (the `-Initial` path now supplies exactly `--runtime win-x64`; the normal
    locked path and Attempt 1 child-lock override remain unchanged).
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json`
    (single initial-restore output; required RID target restored).
  - This append-only Attempt 2 Coder Result.
  Attempt 1's `NuGet.config` mapping remains present but was not edited in
  Attempt 2. No C#, csproj, Runtime, TASK-048 source, or prior result was
  changed.
- Source mapping preserved from Attempt 1: the only source is `nuget.org` at
  `https://api.nuget.org/v3/index.json`; its patterns are exactly
  `YamlDotNet`, `Microsoft.NETCore.App.Runtime.win-x64`,
  `Microsoft.WindowsDesktop.App.Runtime.win-x64`, and
  `Microsoft.AspNetCore.App.Runtime.win-x64`. No wildcard, feed, credential,
  or user-level configuration was added.
- Commands and exit codes:
  - `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1 -Initial`
    -> exit `0` (`40.345` seconds). This was the only Harness initial RID
    restore. Both package-owned assets isolation assertions passed.
  - The first read-only RID gate probe -> exit `1` with
    `provider_child_lock_not_isolated` because the ad hoc probe incorrectly
    required the child and ordinary Provider locks to have equal digests.
    No restore was rerun. A corrected read-only inspection confirmed that the
    differing child digest is the expected RID-bearing isolated lock and that
    all actual RID/source/cache/lock criteria passed.
  - One package-owned `Invoke-ProjectServiceLockedRestore` invocation for
    run `task050-coder-20260921T031150Z`: its `dotnet restore` exited `0`
    (reported restore time `5.71` seconds), then its lock-digest assertion,
    cache-isolation assertion, and `cache-ready.json` publication completed.
    The enclosing command exited `1` after the restore when constructing the
    evidence log summary; there was no second Project Service restore.
- Lock targets and SHA-256 evidence:
  - Harness lock before/after:
    `56e8ec334fb66bdcdc4d0742f568662311b897a6fe4ae81ebb416c4c9054eb76`
    -> `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`;
    targets are `net10.0` and `net10.0/win-x64`, while the existing
    `net10.0` project/YamlDotNet graph is unchanged.
  - Ordinary Provider lock remained
    `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
    with only `net10.0`. The package-owned RID child lock is separate at
    `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1/artifacts/UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json`,
    digest `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    with `net10.0` and `net10.0/win-x64`.
  - Other protected locks remained unchanged: Project Service
    `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
    Project Service validation
    `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
    Fact Aggregator runtime
    `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    Fact Aggregator `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
    Fact Aggregator validation
    `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
    Stable Reader Harness
    `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
    and Stable Reader
    `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- Source/cache evidence:
  - Provider Harness and Provider POC assets each recorded only
    `https://api.nuget.org/v3/index.json` and the package-local cache
    `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1/toolchain/packages`.
  - Project Service assets recorded only
    `https://api.nuget.org/v3/index.json` and
    `.codex-artifacts/unityresdb-validation/cache/nuget-packages`.
  - Project Service source snapshot SHA-256 remained
    `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`.
    `cache-ready.json` completed at `2026-09-21T03:11:58.5827906Z` with all
    nine post-restore lock digests above.
- Evidence and cleanup: the validation run remains at
  `.codex-artifacts/unityresdb-validation/runs/project-service/task050-coder-20260921T031150Z`.
  Its recorded creator process is no longer running. The expected
  `evidence/project-service/task050-coder-20260921T031150Z/result.json` does
  not exist because finalization failed before evidence publication and
  cleanup; cleanup outcome is therefore `NOT RUN`, and the run was preserved
  rather than removed. Staging remained empty; no add, commit, or push was
  performed.
- Original errors:
  - Corrected diagnostic-only probe error:
    `provider_child_lock_not_isolated` (invalid equality predicate; no actual
    child-lock drift).
  - Authoritative stop error from the Project Service wrapper:
    `The property 'Count' cannot be found on this object. Verify that the property exists.`
    No NuGet, locked-restore, protected-lock, source-isolation, or cache-
    isolation error occurred.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service host,
  Worker, Index, Dataset capture, Full Rebuild, and performance validation:
  `NOT RUN`.
- `next_handoff`: owner=`Planner/User`; action=`review the successful bounded
  restore and preserved run, then decide whether to authorize a cleanup/evidence-only
  recovery without repeating either restore`; gate=`TASK-050 remains blocked
  on missing immutable Project Service result.json and uncompleted owned-run
  cleanup; TASK-049 and TASK-048 remain blocked`; dispatch_status=`blocked_on_TASK-050`.

### Coder Result - Attempt 3 - 2026-09-21 - PARTIAL/BLOCKED

- Verdict: `PARTIAL` / `BLOCKED`. The evidence/cleanup-only recovery stopped
  at its first read-only preflight error, before evidence publication or
  cleanup. The preserved run owner record matched the repository, suite, run
  id, and resolved path; creator PID `35420` with start ticks
  `639255571101569001` was no longer running; the run tree had no reparse
  point; the current source snapshot remained
  `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`;
  and cache identity plus all nine current protected lock digests matched
  `cache-ready.json`. The next timestamp predicate raised
  `task050_cache_ready_timestamp_drift` because PowerShell materialized the
  JSON timestamp as a date value and the ad hoc predicate compared it with the
  expected string using type-sensitive `-cne`. This was a probe defect, not
  evidence of a changed timestamp, but the attempt did not retry or advance
  past the first reported drift failure.
- Attempt: `3`.
- Preserved run id: `task050-coder-20260921T031150Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Changed files attributable to this attempt:
  - This append-only Attempt 3 Coder Result in
    `docs/tasks/TASK-050-validation-runtime-pack-source-mapping.md`.
  No validation helper, production C#, csproj, Runtime, TASK-048 source,
  NuGet configuration, or lock file was changed.
- Restore proof: the Attempt 2 Harness initial RID restore and Project Service
  locked restore were not rerun. No `dotnet`, build, test, Unity, Unity MCP,
  Runtime, Service host, Worker, Index, Dataset capture, or Full Rebuild
  command was invoked in Attempt 3.
- Ownership/evidence/cleanup:
  - Ownership validation: `PASS`; the exact owned run path remained
    `.codex-artifacts/unityresdb-validation/runs/project-service/task050-coder-20260921T031150Z`.
  - Abandoned-owner eligibility: `PASS`; the recorded creator process had
    exited.
  - Source and protected-lock preflight: `PASS` through source digest, cache
    identity, and nine-lock equality.
  - Remaining cache/assets/source-mapping preflight: `NOT RUN` after the first
    predicate error.
  - Immutable Project Service `result.json`: `NOT RUN`; it remains absent.
  - Supported ownership cleanup: `NOT RUN`; the owned run remains preserved.
- Original error:
  `task050_cache_ready_timestamp_drift`.
- Build, focused selector, Unity, Unity MCP, Runtime, Project Service restore
  or host, Worker, Index, Dataset capture, Full Rebuild, and performance
  validation: `NOT RUN`.
- Staging, commit, and push: `NOT RUN`.
- `next_handoff`: owner=`Planner/User`; action=`review this immutable
  Attempt 3 preflight failure and decide whether to authorize a fresh
  evidence/cleanup-only attempt using an ordinal comparison against the raw
  JSON timestamp text or a normalized UTC timestamp value`; gate=`TASK-050
  remains blocked on missing immutable Project Service result.json and
  uncompleted owned-run cleanup; TASK-049 and TASK-048 remain blocked`;
  dispatch_status=`blocked_on_TASK-050`.

### Coder Result - Attempt 4 - 2026-09-21 - PASS/READY FOR VERIFICATION

- Verdict: `PASS` / `READY FOR VERIFICATION`. This final authorized automatic
  recovery completed evidence publication and ownership-safe cleanup for the
  preserved Attempt 2 run. It did not repeat the successful Harness initial
  RID restore or Project Service locked restore.
- Attempt: `4`.
- Preserved run id: `task050-coder-20260921T031150Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Changed files attributable to this attempt:
  - `.codex-artifacts/unityresdb-validation/evidence/project-service/task050-coder-20260921T031150Z/result.json`
    (canonical immutable Project Service evidence).
  - This append-only Attempt 4 Coder Result in
    `docs/tasks/TASK-050-validation-runtime-pack-source-mapping.md`.
  No product C#, csproj, TASK-048 source, restore mapping, validation helper,
  NuGet configuration, or lock file was changed.
- Recovery preflight:
  - Exact ownership: `PASS`; repository identity, suite, run id, and resolved
    run path matched the owned run record.
  - Abandoned-owner eligibility: `PASS`; creator PID `35420` with start ticks
    `639255571101569001` was no longer running.
  - Reparse containment: `PASS`; the full owned run tree contained no reparse
    point.
  - Source snapshot: `PASS`;
    `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`.
  - Cache identity and protected locks: `PASS`; schema
    `unity-resdb-validation-cache-ready-v1`, repository identity
    `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
    and all nine current protected lock digests matched `cache-ready.json`.
  - Cache-ready timestamp: `PASS`; raw JSON string
    `2026-09-21T03:11:58.5827906Z` matched by
    `StringComparison.Ordinal`. No `ConvertFrom-Json` date/string comparison
    was used.
  - Existing immutable result collision: `PASS`; the target `result.json` was
    absent before publication.
- Evidence and cleanup:
  - Canonical evidence status is `success`, command identity is
    `project-service-locked-restore`, source snapshot is the digest above,
    reported restore elapsed time is `5710` milliseconds, original error is
    `none`, and cleanup outcome is `removed`.
  - Evidence SHA-256:
    `db40f2f22dad5e71c4f831f9d877a101a47f29f7a50330fe494a2a5251947874`.
  - Supported cleanup used `Remove-ValidationWorkspaceRun -AllowAbandoned`,
    which revalidated exact ownership and no-reparse containment before
    deleting only
    `.codex-artifacts/unityresdb-validation/runs/project-service/task050-coder-20260921T031150Z`.
    Post-check confirmed that exact run path is absent.
- Restore proof: the Attempt 2 Harness initial RID restore and Project Service
  locked restore were not rerun. No `dotnet`, restore, build, focused test,
  Unity, Unity MCP, Runtime, Project Service host, Worker, Index, Dataset
  capture, or Full Rebuild command was invoked in Attempt 4.
- Original errors retained for recovery lineage:
  - Attempt 2 authoritative finalization error:
    `The property 'Count' cannot be found on this object. Verify that the property exists.`
  - Attempt 3 preflight probe error:
    `task050_cache_ready_timestamp_drift`; resolved in this attempt by the raw
    JSON ordinal timestamp comparison, without rerunning restore.
- Staging, commit, and push: `NOT RUN`.
- `next_handoff`: owner=`Verifier`; action=`perform one read-only verification
  of the frozen TASK-050 scope, canonical evidence, exact cleanup outcome,
  source mapping, RID-bearing Harness lock, source/cache isolation, and nine
  protected locks without rerunning restore`; gate=`TASK-050 coder evidence
  and cleanup are complete; TASK-049 and TASK-048 remain blocked pending
  Verifier verdict`; dispatch_status=`ready_for_verifier`.

## Verifier Result - Attempt 4 (2026-09-21, frozen-scope read-only review)

- `verifier`: `resdb.verifier.standard`
- `verdict`: `PASS`
- `reviewed_branch`: `codex/resdb-development`
- `reviewed_head`: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- `source_identity`: current Project Service validation source digest
  `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`,
  matching the canonical evidence; repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`
  matches both evidence and cache-ready records.
- `source_mapping`: PASS. `NuGet.config` has only `nuget.org` at
  `https://api.nuget.org/v3/index.json`, with exactly `YamlDotNet` and the
  three required runtime-pack IDs (`Microsoft.NETCore.App.Runtime.win-x64`,
  `Microsoft.WindowsDesktop.App.Runtime.win-x64`,
  `Microsoft.AspNetCore.App.Runtime.win-x64`); no wildcard, extra feed,
  credential, or user-level mapping was found.
- `restore_helper`: PASS by source inspection. The initial branch supplies
  `--runtime win-x64`, `--force-evaluate`, and unlocked regeneration; the
  normal branch remains `--locked-mode`. The RID-propagated Provider child
  lock is redirected to package-owned artifacts only for the initial branch.
- `lock_binding`: PASS. Current Harness lock SHA-256 is
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  with `net10.0` and `net10.0/win-x64`; its existing `net10.0` graph retains
  the project edges and `YamlDotNet 18.1.0`. Ordinary Provider lock remains
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38` with
  only `net10.0`; the package-owned RID child lock is distinct,
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  with both targets and the same `YamlDotNet 18.1.0` pin.
- `protected_locks`: PASS. All nine current protected lock digests equal the
  immutable `cache-ready.json` record, including the Harness and ordinary
  Provider locks; no protected lock drift was observed.
- `service_evidence`: PASS. Canonical evidence is present at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task050-coder-20260921T031150Z/result.json`,
  SHA-256
  `db40f2f22dad5e71c4f831f9d877a101a47f29f7a50330fe494a2a5251947874`.
  It parses with the exact v1 property set, binds the expected repository,
  suite, run ID, source digest, `status=success`, command identity
  `project-service-locked-restore`, `original_error=none`, and
  `cleanup_outcome=removed`.
- `cache_and_cleanup`: PASS. `cache-ready.json` has the expected schema,
  repository identity, raw UTC timestamp, and nine matching lock digests.
  The exact owned run path
  `.codex-artifacts/unityresdb-validation/runs/project-service/task050-coder-20260921T031150Z`
  is absent after cleanup; no reparse-point residue is present. Provider
  assets use the package-local cache
  `FixtureProject/Library/ResDB/poc/unity-yaml-provider-v1/toolchain/packages`;
  the Project Service cache remains under
  `.codex-artifacts/unityresdb-validation/cache/nuget-packages` per the
  immutable Attempt 2 source/cache evidence.
- `change_scope`: PASS. The observed NuGet mapping/helper changes and
  Harness lock are within the approved TASK-050 boundary. Existing unrelated
  dirty worktree files were inspected only for attribution and were not
  treated as TASK-050 changes; no staging, commit, or push was performed.
- `NOT RUN`: no restore, build, focused test, Unity, Unity MCP, Runtime,
  Project Service host, Worker, Index, Dataset capture, Full Rebuild, or
  performance command was invoked by this Verifier. Attempt 4's accepted
  recovery-only evidence was not rerun.
- `remaining_risks`: this PASS covers only the frozen validation-toolchain
  mapping, lock, evidence, isolation, and cleanup contract. Runtime behavior,
  build/test correctness, Unity/MCP integration, and Full Rebuild acceptance
  remain outside scope and unverified.
- `next_handoff`: owner=`Planner/User`; action=`record TASK-050 PASS and
  resume the separately gated TASK-049 locked verification`; gate=`TASK-050
  frozen scope is accepted; TASK-049/TASK-048 may proceed only under their
  own authorization and acceptance rules`; dispatch_status=`ready_for_planner`.
