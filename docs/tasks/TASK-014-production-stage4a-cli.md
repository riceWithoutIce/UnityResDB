# TASK-014: Production Stage 4A CLI

## Status

DONE

- Parent task: `TASK-013`

## Execution Profiles

- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: this is a narrow implementation change, but it crosses the
  production executable boundary, raw CLI forwarding, fail-closed exit codes,
  output sanitization, and distribution verification. Incorrect routing could
  expose validation-only commands or change production behavior.

## Objective

Expose the three already contracted representative-project Stage 4A commands
through the single production `UnityResDB.Sidecar` executable:

```text
representative-prepare-manifest
representative-compose-entry
representative-preflight
```

Reuse one production command implementation shared with the existing Project
Service CLI. Preserve each command's current arguments, validation, side
effects, output sanitization, and exit-code contract. Do not add a second
production executable or duplicate the command implementations.

## Problem Statement

The three commands are implemented by the Project Service CLI, but a production
publish compiles that project as a library and exposes only
`UnityResDB.Sidecar.exe`. The Sidecar command allowlist currently does not route
the three Stage 4A entries, so the production Runtime returns `Unknown command`
before Dataset Manifest capture begins.

This is a production integration gap, not a representative-project path,
settings, Unity, MCP, or resource-content failure.

## Scope

- Refactor the Project Service's existing representative CLI handling into one
  production-available dispatcher or equivalent shared API.
- Keep the Project Service POC executable behavior by delegating its three
  existing command branches to that shared implementation.
- Add an exact three-command allowlist in the Sidecar entry point and forward
  each command's raw argument tail to the shared implementation.
- Update Sidecar help so the three production commands and their contracted
  argument shapes are discoverable.
- Extend focused Sidecar command-routing tests and the production distribution
  verification needed to prove that the published single executable exposes
  the commands without validation-Harness artifacts.
- Update only directly adjacent generic CLI documentation if an existing usage
  list would otherwise remain factually incorrect. Do not change the Stage 4A
  contract semantics.

Expected implementation paths are limited to:

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`;
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/`;
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/tests/UnityResDB.Sidecar.Tests/`;
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Verify-Distribution.ps1`;
- directly adjacent generic README/help text only when required; and
- this task card's append-only Result section.

If implementation requires a path outside this list or a protocol/schema
change, stop and return the required scope expansion to Planner.

## Command Boundary

- The Sidecar production allowlist gains exactly the three commands named in
  the Objective. Do not expose `focused-*`, contract-test, POC-only, repair,
  runtime installation, profile activation, build-control, or other Project
  Service commands through this change.
- Forward the raw argument tail without converting it to the Sidecar's
  single-value option dictionary. `representative-prepare-manifest` must retain
  repeated `--root` and `--exclude` arguments exactly and in order.
- Use the existing strict parsers and project-local containment checks. Do not
  introduce alternate defaults, path discovery, implicit roots/excludes,
  retries, fallback executables, or environment-dependent behavior.
- Preserve current command exit semantics:
  - prepare: `0` published, `1` no trustworthy dataset published;
  - compose: `0` entry published, `1` no trustworthy entry published;
  - preflight: `0` ready, `2` valid blocked result, `1` no trustworthy result.
- Preserve bounded, sanitized console output. Production output must not reveal
  a project path, source path, consumer identity, dataset identity/hash,
  authorization value, machine/user identity, endpoint, PID, or run-specific
  identifier.
- Exceptions must remain fail-closed and must not cause a second dispatch,
  retry, partial publication, or fallback to another entry point.

## Distribution Boundary

- `UnityResDB.Sidecar.exe` remains the only production executable entry point.
- `UnityResDB.ProjectService.Poc` remains a production library dependency; do
  not publish or install it as a second independently supported executable.
- Production output must remain self-contained for the existing target, retain
  its existing native/runtime/license checks, and contain no validation
  Harness assembly, executable, runtimeconfig, deps, or command surface.
- Distribution verification must fail if any of the three command names is
  absent from the production Sidecar help/capability surface or if the single
  entry-point/no-Harness boundary drifts.
- Do not publish, install, activate, or copy the changed Runtime into a Unity or
  representative project in this task.

## Constraints

- Use generic library wording. Do not record or disclose a consumer project,
  repository, physical path, resource name/content/hash, machine/user identity,
  endpoint, PID, or run-specific evidence in source, tests, documentation, task
  results, or commits.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it
  for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a
  background Unity validation process.
- If Unity MCP is unavailable, do not probe, reconnect, repair, or reconfigure
  it. Unity MCP is not required for this task.
- Do not access, enumerate, hash, or inspect a representative/external project
  or any large source. Tests may use only bounded generated filesystem inputs
  owned by the focused test and must release and clean them.
- Do not invoke Dataset Manifest capture, composition, or preflight against a
  real project. Do not run an Index Worker, Project Service, Full Rebuild,
  Parser/Provider workload, SQLite generation, or representative canary.
- Preserve all unrelated and protected local state. Do not scan, stage, clean,
  overwrite, or regenerate Fixture Package/MCP settings, bootstrap assets, or
  existing `Library/ResDB` evidence.
- Before reading a log or generated output, inspect its byte size and line
  count; read only the bounded portion needed for this task.
- Do not perform broad `git diff`, full-history inspection, full regression, or
  repeated repository-state checks.
- Do not stage, commit, push, create a branch/worktree, or request a commit as a
  prerequisite. The User decides persistence after the complete task result.

## Non-goals

- Retrying, repairing, or rewriting `TASK-013` Stage B evidence.
- Deploying or activating a Runtime in any Unity project.
- Performing a representative Dataset Manifest capture or Stage 4A preflight.
- Starting a complete representative index or measuring its performance.
- Changing Stage 4A schemas, roots/excludes, authorization, capacity limits,
  execution profiles, Parser/Worker concurrency, SQLite, or source semantics.
- Renaming production assemblies or reorganizing unrelated CLI commands.
- General CLI framework, argument-parser, logging, or architecture refactoring.

## Acceptance Criteria

- [ ] The published production Sidecar recognizes exactly the three Stage 4A
  command names and no additional Project Service validation/POC commands.
- [ ] Sidecar and the Project Service POC delegate to one shared production
  implementation; Stage 4A command parsing or behavior is not duplicated.
- [ ] Raw repeated `--root` and `--exclude` arguments reach the existing prepare
  parser without loss, reordering, dictionary collapse, or default injection.
- [ ] Prepare, compose, and preflight retain their documented success, blocked,
  and error exit codes and fail-closed publication behavior.
- [ ] Help/capability output lists all three entries, remains bounded and
  sanitized, and production distribution verification rejects a missing entry.
- [ ] A production-mode publish contains one Sidecar executable, the required
  Project Service library, and zero validation-Harness artifacts or alternate
  production executables.
- [ ] Focused generated-input tests prove command recognition, raw argument
  preservation, rejection of non-allowlisted Project Service commands, exit
  code propagation, no retry, and sanitized output.
- [ ] Production Release compilation/publish completes with zero warnings and
  zero errors using the locked dependency graph.
- [ ] No Unity, representative project, large resource, Runtime deployment,
  index build, or unrelated repository state is touched.

## Verification

- Add one deterministic Sidecar test selector named
  `--focused-representative-cli`. It must run only the new command-routing and
  production-boundary fixtures and use bounded generated filesystem inputs.
- Run that selector once against the production-mode Sidecar build/publish
  output. Record passed/total, wall time, exit code, and zero unexpected cases.
- Run `Verify-Distribution.ps1` once against a task-owned production publish
  directory without installing or activating it in a Unity project. The check
  must retain the existing native, dependency, license, version, single-entry,
  and no-Harness assertions and add the three-command availability assertion.
- Build/publish with the repository's locked SDK and dependency graph. Start
  with `--no-restore`; if one locked restore is genuinely required, record why,
  run it once without changing lock files, and verify the relevant lock hashes
  remain unchanged.
- Adjacent regression suite: the existing generated Project Service
  representative command fixtures only. Do not run the complete Project
  Service suite, complete Sidecar suite, Unity tests, or full repository
  regression.
- Expected duration: `<= 10 minutes`. If expected or actual work exceeds 10
  minutes, stop before starting another check and notify the User.

## Result

Coder and Verifier append concise, sanitized changed-file, focused-verification,
original-error, and remaining-risk results here. Do not include local paths,
private identities, generated input contents, or representative-project data.

## Next

- Actor: User/Planner
- Action: decide whether to persist the accepted dirty snapshot. Do not deploy
  a Runtime, retry TASK-013 Stage B, or enter a representative canary until a
  separate authorization and deployment decision is recorded.

### Coder Result - 2026-09-07

- Status: `COMPLETE`. Source identity is `7a697554e440984feceae4534f85579960b752b2` on `codex/resdb-development`; the result binds the current dirty snapshot. No staging, commit, push, Runtime installation, or activation occurred.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectCommandDispatcher.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/tests/UnityResDB.Sidecar.Tests/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/tests/UnityResDB.Sidecar.Tests/RepresentativeCliFocusedTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Verify-Distribution.ps1`
  - this task card, for this append-only result.
- Implementation: the three representative commands now have one production dispatcher containing the existing strict parsers, operations, sanitized output, and `0/1/2` exit semantics. The POC entry delegates to it. Sidecar has an explicit three-case allowlist and passes `args[1..]` directly; its option dictionary is not used. Help exposes exactly these three representative commands. No other Project Service command is routed.
- Focused tests: the new `--focused-representative-cli` selector invokes the unpublished production Sidecar output with generated bounded inputs. It verifies exact raw-tail order with repeated `--root` and `--exclude`, one dispatch and direct exit-code propagation, exact help allowlist, generated prepare publication, sanitized compose/preflight failures, absence of partial outputs, and rejection of a non-allowlisted focused command. The adjacent Project Service selector runs only the existing dataset, composition, and preflight fixtures, including shared preflight ready `0` and blocked `2` propagation.
- Restore/build evidence:
  - initial production-mode `Release --no-restore` build: exit `1`; original error `NETSDK1004` for the missing task-owned Sidecar test assets file;
  - the single locked restore attempt: exit `0`, pinned SDK `10.0.300`; all 11 relevant lock-file SHA-256 values were unchanged;
  - first production test-graph build after restore: exit `1`; original error was four `CS0433` collisions caused by a proposed broad test friend-assembly seam. The seam was removed and is absent from the final snapshot;
  - final production-mode Release build: exit `0`, warnings `0`, errors `0`;
  - production self-contained Sidecar publish with `--no-restore`: exit `0`.
- Test evidence:
  - published Sidecar `--focused-representative-cli`: exit `0`, `5/5`, unexpected cases `0`, wall time approximately `1.9 s`;
  - first adjacent POC-host invocation: nonzero with original `MissingMethodException` because the incremental build reused the production-library output;
  - explicit non-production POC-host rebuild: exit `0`, warnings `0`, errors `0`; focused representative fixtures: exit `0`, `28/28`, wall time approximately `12.5 s`;
  - `Verify-Distribution.ps1` against the task-owned unpublished directory: exit `0`; one `UnityResDB.Sidecar.exe`, required Project Service library present, validation Harness artifacts `0`, and exactly three representative help entries;
  - PowerShell parse, `git diff --check`, scoped trailing-whitespace scan, and generic disclosure scan: exit `0` or findings `0` as applicable.
- `NOT RUN`: complete Sidecar or Project Service suites, full repository regression, Unity or Unity MCP, Service, Worker, Parser/Provider workload, Index, Full Rebuild, representative/external project access, large resources, Stage B retry, Runtime deployment, installation, activation, or publication to a Unity project.
- Protected state: existing Fixture package/settings/bootstrap, MCP configuration, generated `Library/ResDB` evidence, Planner documents, and unrelated root entries were not inspected beyond admission, modified, cleaned, staged, or committed. All generated validation inputs and outputs were isolated below one temporary minimal project.
- Remaining risk: no real representative-project command was executed, by contract. The focused evidence proves the production routing and generated-input boundaries but does not replace a separately authorized representative Stage 4A run or full regression.
- Completed: shared production implementation, exact Sidecar allowlist/raw forwarding, help/distribution enforcement, focused generated-input tests, adjacent representative fixtures, and frozen validation.
- Next actor: `resdb.verifier.deep`.
- Next action: perform read-only frozen-scope verification of the stable dirty snapshot, rerun only the permitted focused selector and distribution check if needed, and return findings to User/Planner without expanding into Stage B or deployment.

### Verifier Result - 2026-09-07

- Status: `PASS`. The frozen source identity matches `7a697554e440984feceae4534f85579960b752b2`; staging was empty and the reviewed implementation remained an uncommitted dirty snapshot.
- Findings: none. No `BLOCKER` or `FOLLOW-UP` was found within the frozen TASK-014 scope.
- Static acceptance: Sidecar has exactly the three representative command cases, dispatches before its option dictionary, and forwards `args[1..]` once to the shared production dispatcher. The Project Service POC delegates the same three commands to that dispatcher. Existing strict parsers and containment checks remain in use; prepare/compose/preflight preserve `0/1/2`, sanitized bounded output, and fail-closed exception behavior without retry or fallback.
- Help/distribution acceptance: help exposes exactly the three contracted representative entries. Distribution verification retains the native, dependency, license, version, and self-contained checks and passed the one-Sidecar-executable, required Project Service library, exact representative help allowlist, and zero validation-Harness assertions.
- Independent focused evidence:
  - published Sidecar `--focused-representative-cli`: exit `0`, `5/5`, unexpected cases `0`, wall time approximately `1.0 s`;
  - adjacent generated Project Service representative fixtures: exit `0`, `28/28`, wall time approximately `8.9 s`;
  - `Verify-Distribution.ps1` against the existing task-owned unpublished production directory: exit `0`, wall time approximately `0.5 s`;
  - scoped diff whitespace and physical-path disclosure checks: findings `0`.
- Original errors: the Coder errors remain preserved verbatim in the Coder Result. The first Verifier adjacent command was rejected before process creation by the local command wrapper with `rejected: blocked by policy` because of its cleanup command form; it created no test scope and ran no selector. The single actual selector invocation used an equivalently bounded cleanup API, passed, and removed its temporary scope.
- `NOT RUN`: restore, build, publish, complete Sidecar or Project Service suites, full repository regression, Unity or Unity MCP, Service, Worker, Parser/Provider workload, Index, Full Rebuild, representative/external project access, large resources, Stage B, Runtime deployment, installation, or activation.
- Protected state: no protected or unrelated repository state was modified, cleaned, staged, or committed. Verifier-created generated inputs were bounded to one temporary scope and removed.
- Remaining risk: no real representative-project command or full regression was run, by contract. This PASS validates the production CLI integration and generated-input boundary only.
- Completed: frozen-scope read-only acceptance of shared dispatch, exact allowlist/raw forwarding, exit and sanitization semantics, help, focused fixtures, and distribution boundary.
- Next actor: User/Planner.
- Next action: decide whether to accept and persist the current dirty snapshot. Do not automatically enter Stage B, deployment, or a complete run.
