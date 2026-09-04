# TASK-008: Complete Lifecycle Source Closure

## Status

DONE

- Parent task: `TASK-007`
- Priority: `P0` because the tracked lifecycle implementation required a complete, coherent source snapshot.
- Active actor: `none`
- Active writer: `none`
- Dispatch: `resdb.coder.standard` execution and `resdb.verifier.standard` frozen-scope review are complete.
- Closure decision: `PASS`; the exact two-file source closure is accepted.
- Persistence: committed as `cecd6dc06d5ee814868723059f2e97ed783ed2da` (`Complete durable lifecycle source closure`).

## Source Snapshot

- Branch: `codex/resdb-development`
- Base HEAD: `5c655628cfbdfa1cd1ea7c610425d1e836054183`
- Accepted source commit: `cecd6dc06d5ee814868723059f2e97ed783ed2da`
- Related implementation commit: `5ebc8d5` (`Fix durable index lifecycle recovery identity`)
- Related contract commit: `5c65562` (`Document durable index lifecycle contract`)
- Accepted source fingerprints:
  - `Program.cs`: `b2c1f9d4cd3a7f72cb21f96c2e8e6063a33390ef3f758b85865c80e084d7a899`
  - `ProjectServiceCoordinator.cs`: `83db1eb815c2f2cf9136fc6af8c9d052d31ae4be540b565f3fc37a781b71e15d`

## Execution Profiles

- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: this was a two-file source-closure and reproducibility check over already reviewed behavior; it did not authorize lifecycle redesign.

## Objective

Complete the tracked source closure for the accepted durable lifecycle implementation. At task creation, `ExternalControlAdapter` called `ProjectServiceCoordinator.AdoptRecoveredJob`, while the matching coordinator method and the accepted focused verification dispatch entries had not yet been persisted together in a tracked source snapshot.

Preserve the two accepted residual changes, prove that they build as one coherent module, and persist the exact reviewed source closure after explicit User authorization.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectServiceCoordinator.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
- This task card's result summary

## Constraints

- Do not change lifecycle semantics. Preserve the accepted `AdoptRecoveredJob` implementation and the `focused-lifecycle` / `focused-host` dispatch entries unless a compile error proves that a minimal correction is required.
- Do not edit or include any other implementation, contract, Roadmap, task card, FixtureProject, MCP, package, settings, bootstrap, generated evidence, or external-project path.
- Preserve `.codex/config.toml`, all declared FixtureProject local state, and `FixtureProject/Library/ResDB/**` without staging, cleanup, regeneration, or inspection beyond the minimum declared by the task.
- Coder and Verifier do not commit, push, stage broadly, launch Unity, create a Unity project, start BatchMode, deploy Runtime, or operate Unity MCP.
- Do not query AIServer Memory or Wiki. Do not run a full regression, Unity Test Runner, full index, representative-project check, or large-source read.
- Trust the accepted TASK-007 focused evidence. Do not repeat `focused-lifecycle` or `focused-host` unless the bounded build contradicts that evidence.
- Use bounded inspection only. Do not use a full-repository diff or broad log scan.

## Non-goals

- No new recovery behavior, receipt field, error code, fixture, or control-plane command.
- No runtime deployment or TASK-004 focused recheck.
- No sanitization or persistence decision for TASK-003, TASK-004, or TASK-005 evidence.
- No Coder or Verifier commit. Source persistence remains a separate User-authorized action after acceptance.

## Acceptance Criteria

- [x] `ExternalControlAdapter`'s call to `AdoptRecoveredJob` resolves to the intended method in `ProjectServiceCoordinator.cs` with its idle-state and single-worker ownership checks intact.
- [x] `Program.cs` exposes the accepted `focused-lifecycle` and `focused-host` entries without changing normal command dispatch.
- [x] The two source files match the frozen Source Snapshot fingerprints.
- [x] The affected Project Service validation build succeeds with `0` warnings and `0` errors using the locked toolchain, `win-x64`, `--no-restore`, and `ResDBValidationHarness=true` settings.
- [x] Scoped whitespace checks pass, staging remains empty during Coder and Verifier work, and protected paths remain unchanged.
- [x] Coder reports the exact two-file source closure directly to Verifier; Verifier checks only this closure and its bounded build evidence.
- [x] The accepted two-file source snapshot is persisted only after explicit User authorization.

## Verification

- Static closure: confirm that `ExternalControlAdapter.AdoptRecoveredJob` and the coordinator definition use the same member and expected job identity.
- Fingerprints: recompute SHA-256 for the two scoped source files and compare them with `Source Snapshot`.
- Affected-module build profile: locked .NET SDK, `Release`, project RID `win-x64`, `--no-restore`, `ResDBValidationHarness=true`, and shared compilation disabled when required by an existing file lock.
- Format check: run scoped whitespace checks over the two source files and this task card without broadly staging unrelated files.
- Expected duration: `<= 10 minutes`.
- Adjacent regression suite: `none`; TASK-007 already has accepted `focused-host 2/2` and `focused-lifecycle 9/9` evidence for this snapshot.

## Result

### Coder Result - 2026-09-04

- Verdict: `PASS`; the frozen two-file source snapshot required no additional source edits.
- Static closure: `ExternalControlAdapter` passes `expectedJobId` to `ProjectServiceCoordinator.AdoptRecoveredJob`. The definition retains the idle/stopped admission check, exactly-one active-worker check, recovered job identity assignment, and `Running` transition. `Program.cs` retains the accepted `focused-lifecycle` and `focused-host` branches before normal contract-suite dispatch.
- Fingerprints: both scoped files match the SHA-256 values recorded in `Source Snapshot`.
- Build profile: .NET SDK `10.0.300`, `Release`, project RID `win-x64`, `--no-restore`, `ResDBValidationHarness=true`, and `UseSharedCompilation=false`. The run reused the previously provisioned locked dependency graph and isolated temporary artifact roots.
- Build result: exit `0`; `0` warnings; `0` errors; elapsed `00:00:16.30`. The expected `Release/net10.0/win-x64/UnityResDB.ProjectService.Poc.dll` output was produced.
- Original error retained in normalized form: the first direct build attempt exited `1` with `NETSDK1004` because the default Harness assets file was absent and `NU1004` because a command-line RID did not match the existing provider lock. No restore was run. The accepted rerun used the locked artifact graph and project-local RID.
- Scoped checks: source whitespace check exit `0`; the untracked task-card wrapper reported `PASS`; staging remained empty. Git emitted only line-ending conversion notices.
- Protected state: pre-existing `.codex` and FixtureProject package/settings/bootstrap state remained unchanged and unstaged. No cleanup, Unity/MCP action, commit, or push occurred during Coder execution.
- Focused suites: `NOT RUN` as required. TASK-007's accepted `focused-lifecycle 9/9` and `focused-host 2/2` evidence was not repeated because the build did not contradict it.
- Remaining risks: Unity/runtime deployment, live crash or power-loss behavior, full regression, and external-project validation remain `NOT RUN` by scope.
- Handoff: sent directly to `resdb.verifier.standard` for frozen-scope review.

### Verifier Result - 2026-09-04

- Verdict: `PASS` for the frozen TASK-008 source-closure gate.
- Review boundary: read-only and limited to the two scoped source files, the recorded bounded build evidence, format/staging checks, and protected-path status.
- Static closure: `PASS`. The recovered job identity flows into `AdoptRecoveredJob`; the coordinator preserves idle/stopped admission, single-worker ownership, recovered identity assignment, cancellation reset, and the `Running` transition. The focused dispatch entries precede normal contract-suite dispatch.
- Frozen fingerprints: `PASS`; both files match the SHA-256 values recorded in `Source Snapshot`.
- Affected-module build evidence: `PASS`; the Coder's locked build used SDK `10.0.300`, project RID `win-x64`, and the normalized profile above, producing exit `0`, `0` warnings, and `0` errors in `00:00:16.30`. Verifier did not rerun the build or mutate artifacts.
- Original error classification: retained as historical `NETSDK1004` / `NU1004` evidence and superseded by the successful locked-artifact build.
- Scoped checks: `PASS`; the source diff contained exactly the two intended files, whitespace checks passed, and staging remained empty during review.
- Protected state: `PASS`; declared local-only state was not modified, staged, cleaned, regenerated, or broadly audited. No Unity/MCP, focused suite, full regression, restore, commit, or push was performed by Verifier.
- Remaining risks: Unity/runtime deployment, live crash or power-loss recovery, full regression, external-project validation, and broader generated-state inspection remain `NOT RUN` by scope.

### Persistence Result - 2026-09-04

- User authorized persistence of exactly the two accepted source files.
- Commit: `cecd6dc06d5ee814868723059f2e97ed783ed2da` (`Complete durable lifecycle source closure`).
- Commit scope: exactly the two source paths listed under `Scope`; `58` insertions across `2` files.
- Pre-commit fingerprints matched `Source Snapshot`; scoped staged whitespace checks passed.
- This task card was intentionally excluded from the source commit so its machine-local evidence could be sanitized first.
- Raw machine-local commands, usernames, drive letters, temporary/cache paths, and one-run artifact locations are intentionally omitted from this tracked record.

## Next

- Actor: Planner
- Action: Treat TASK-008 as closed and align the next standalone task. Any Unity/runtime deployment, TASK-004 recheck, or broader regression requires its own scope and authorization.
