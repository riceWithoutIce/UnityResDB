# TASK-015: Representative Runtime deployment

## Status

DONE

- Parent task: `TASK-014`

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: this is a bounded operational deployment of an already
  accepted source commit. It changes a selected project's active generated
  Runtime and therefore requires explicit human shutdown and post-deployment
  identity gates, but it does not authorize implementation work.

## Objective

Deploy the production Runtime built from accepted TASK-014 commit
`620e77acd11abe8a4e0e977373dc9b7edcfb9bd5` into one explicitly selected
representative Unity project through the package-owned supported publication
path. Verify that the installed active Runtime exposes the exact three Stage 4A
commands and retains the existing production distribution boundary.

This task prepares a later, separately authorized Stage 4A attempt. It does not
read representative sources, capture a Dataset Manifest, run preflight, or
start an index.

## Local Target Boundary

- The User supplies the selected Unity project root out of band. Do not
  discover, substitute, or record another project.
- The target project name and physical path are local operational inputs. They
  must not appear in this task card, tracked documentation, source, commit
  message, console excerpts, or public summaries.
- Expected writes are restricted to the selected project's generated
  `Library/ResDB` ownership tree.
- Do not run target-project Git/SVN status, diff, history, or broad identity
  scans. Project containment and the supported publisher's ownership checks are
  the authority boundary.

## Human-Controlled Gates

### Gate A: Close

- Ask the User to close the selected Unity Editor project.
- The User's confirmation that the project is closed is required before any
  publication command.
- After confirmation, perform one bounded process/lease check for the selected
  Runtime, Project Service, Worker, and MCP bridge.
- Do not terminate Unity, a Service, Worker, bridge, parent shell, or unrelated
  process automatically. If a matching process or live lease remains, report
  `BLOCKED` and return control to the User.

### Gate B: Publish And Activate

Only after Gate A passes, Planner may invoke the package-owned online
`Publish.ps1` exactly once with the selected project root.

The supported command owns this complete operation:

1. locked dependency restore using the package toolchain;
2. production self-contained .NET `win-x64` Sidecar publish;
3. production distribution verification;
4. generation of a complete `runtime-manifest.json` with relative file paths,
   lengths, and SHA-256 values;
5. installation of the stable project-local launcher; and
6. atomic publication of `active-runtime.json` selecting the verified Runtime.

The publisher recreates its fixed generated Runtime output directory. The
selected Unity project and all matching Runtime processes must therefore remain
closed throughout this gate. If the command fails, preserve the original
bounded error, keep the project closed, and stop. Do not retry, manually copy
or edit files, switch to an alternate feed/flavor, repair the active pointer,
or continue to Gate C without a new User decision.

### Gate C: Read-Only Deployment Verification

After one successful publication, Verifier may inspect only the generated
Runtime boundary:

- active pointer shape, containment, package version, RID, runtime directory,
  manifest name, and manifest SHA-256;
- manifest canonical shape and binding of every distributed file by relative
  path, length, and SHA-256;
- entry-point existence, length, and digest;
- exactly one production `UnityResDB.Sidecar.exe` entry point and the required
  Project Service production library;
- zero Stable Reader, Provider, Project Service, or Sidecar validation-Harness
  executables/assemblies/runtimeconfig/deps artifacts;
- exact help/capability exposure of `representative-prepare-manifest`,
  `representative-compose-entry`, and `representative-preflight`, with no
  additional Project Service POC/focused command exposed;
- package version, native SQLite identity/version, dependencies, licenses, and
  existing distribution checks; and
- zero matching live Runtime/Service/Worker/bridge processes after validation.

Short-lived `version`, `native-info`, and help/distribution verification
processes are permitted. They must not start a Service, Worker, Parser, MCP
bridge, source read, or index operation.

## Constraints

- Use generic library wording. Do not record or disclose a consumer project,
  repository, physical path, resource name/content/hash, machine/user identity,
  endpoint, PID, or run-specific identifier in tracked results or commits.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it
  for this task.
- Planner and Verifier must not launch Unity, create a Unity project, or start
  a background Unity validation process.
- If Unity MCP is unavailable, do not probe, reconnect, repair, or reconfigure
  it. Unity MCP is not needed for this task.
- Do not access, enumerate, open, hash, classify, or parse any representative
  `Assets`, source, or `.meta` content.
- Do not run Dataset Manifest preparation, composition, preflight, Stage B,
  Full Rebuild, full index, incremental index, automatic maintenance, Project
  Service, Worker, Parser/Provider workload, query load, Unity tests, or full
  regression.
- Do not modify Package source, contracts, configuration, execution profiles,
  project `Assets`, `Packages`, `ProjectSettings`, user configuration, VCS
  metadata, or existing index generations/evidence.
- Do not clean, delete, repair, or normalize stale Service-owner evidence as a
  side effect. A matching live owner or lease blocks publication; a known
  non-live descriptor is retained.
- Before reading a log, manifest, or generated output, inspect its byte size
  and line count and read only the required bounded portion.
- Preserve all unrelated and protected state. Do not stage, commit, push,
  create a branch/worktree, or request a commit as a prerequisite.
- The supported publication command is allowed exactly once. A failure or
  interruption consumes the attempt and requires a new User decision.

## Non-goals

- Changing or reviewing TASK-014 implementation.
- Retrying or rewriting TASK-013 evidence.
- Online Runtime hot-swap or zero-downtime deployment.
- Changing Runtime directory versioning, rollback design, package version,
  schemas, execution profiles, SQLite, or Stage 4A semantics.
- Opening the selected Unity project after deployment.
- Running the new Stage 4A commands against representative data.

## Acceptance Criteria

- [ ] The User confirms the selected Unity project is closed before the single
  publication command, and no matching Runtime/Service/Worker/bridge process or
  live lease remains at admission.
- [ ] Source HEAD is exactly the accepted TASK-014 commit and the committed
  TASK-014 implementation paths are clean relative to that commit.
- [ ] The package-owned online production publisher runs exactly once and exits
  `0` without an alternate deployment path or manual Runtime edit.
- [ ] Distribution verification passes all existing native, dependency,
  license, version, single-entry, and no-Harness checks.
- [ ] `active-runtime.json` binds the newly generated canonical Runtime
  Manifest and its exact SHA-256.
- [ ] The Manifest binds the actual entry-point and Project Service library
  lengths and SHA-256 values, and all distributed files remain contained below
  the generated Runtime directory.
- [ ] The installed Sidecar help exposes exactly the three production Stage 4A
  entries and does not expose validation-only Project Service commands.
- [ ] No representative source content is accessed and no Unity, MCP bridge,
  Service, Worker, Parser, index, Dataset capture, composition, or preflight is
  started.
- [ ] No tracked or protected project input is modified; only supported
  generated Runtime/toolchain artifacts below project-local `Library/ResDB`
  are created or replaced.
- [ ] The selected project remains closed and the deployment ends with zero
  matching long-lived Runtime processes.

## Verification

- Gate A: one bounded project/process/lease admission check after explicit User
  close confirmation.
- Gate B: exactly one package-owned online `Publish.ps1` invocation using the
  selected project root and accepted source commit.
- Gate C: reuse the publisher's `Verify-Distribution.ps1` result, then perform
  one bounded installed active-pointer/Manifest/entry-point identity check and
  one exact command-surface check. Do not rerun build, restore, or publish.
- Record publish wall time separately from admission and verification. Do not
  infer Dataset capture or index performance from deployment time.
- Expected duration: `<= 10 minutes`. If the running publication unexpectedly
  exceeds 10 minutes, notify the User and do not start Gate C or any additional
  check until directed. Do not terminate it without User instruction.
- Adjacent regression suite: none. Do not run a full regression.

## Result

Planner records one concise sanitized publication result. Verifier appends one
concise sanitized deployment-verification result. Preserve original errors and
do not overwrite an earlier immutable result.

### Planner Publication Result - 2026-09-07

- Verdict: `PASS` for Gate A and the single supported Gate B publication.
- Source binding: HEAD was exactly the accepted TASK-014 commit
  `620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`; all seven committed TASK-014
  implementation/test/distribution paths were clean relative to that commit,
  and staging was empty.
- Close admission: the User explicitly confirmed that the selected Unity
  project was closed. The bounded process check found zero selected-project
  Unity, Sidecar, Service, Worker, or bridge processes. The existing Service,
  Worker-launch, and Worker lease files were all available and were opened only
  for a non-creating ownership check, then immediately released.
- Execution: the package-owned online `Publish.ps1` entry was invoked exactly
  once. Locked restore, production self-contained `win-x64` publish,
  distribution verification, Runtime Manifest generation, stable launcher
  installation, and active-pointer publication completed with exit `0`. No
  retry, alternate flavor/feed, manual file copy/edit, or recovery path was
  used. Publication wall time was approximately `21.3 s`.
- Runtime identity: the active pointer is bounded and selects a schema-v1
  Runtime Manifest containing `244` files. Its manifest SHA-256 is
  `563225176f680752b8f8755065ceb74759a7187d822ab479744d407a0c14fbf3`, and
  the pointer binds the same digest.
- Product entry: the single `UnityResDB.Sidecar.exe` product entry matches its
  Manifest record with SHA-256
  `ae3ffcf78fc57b872c9b5f4bb922e75f4d9cbb4dad21bd712a0f2f5ad6d3b5e4`.
  The only other executable is the standard self-contained .NET
  `createdump.exe`; it is not a ResDB command entry. The required Project
  Service library matches its Manifest record, and validation-Harness artifacts
  are `0`.
- Command surface: bounded installed help returned exactly the three production
  Stage 4A entries and zero focused/contract-test entries. No Stage 4A command
  itself was invoked.
- Native/distribution boundary: the supported verifier accepted the existing
  dependency, license, version, native-library, single-product-entry, and
  no-Harness checks. Runtime SQLite reported the expected `3.53.3`.
- Post-publication boundary: the selected project remained closed and the
  bounded process recheck found zero selected-project long-lived Runtime,
  Service, Worker, or bridge processes. TASK-014 source paths remained clean
  and staging remained empty.
- Excluded: no Unity/MCP lifecycle action, representative source enumeration or
  read, Dataset capture, composition, preflight, Service/Worker/Parser, index,
  Full Rebuild, tests, full regression, tracked project-input edit, Git staging,
  commit, or push occurred.
- Original errors: none.
- Completed: one supported production Runtime publication and bounded local
  identity check.
- Next actor: `resdb.verifier.deep`.
- Next action: independently verify Gate C against the installed generated
  Runtime only; do not open Unity, access representative sources, or enter
  Stage 4A.

### Verifier Gate C Result - 2026-09-07

- Verdict: `PASS`. HEAD remained the accepted TASK-014 commit
  `620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`, and staging remained empty.
- Bounded-read admission: the active pointer was checked as `300` bytes and
  `8` lines before parsing; the selected Runtime Manifest was checked as
  `42303` bytes and `1228` lines before parsing. No log was read.
- Active binding: the pointer has the exact schema-v1 field set, package
  version `0.3.0-preview.1`, RID `win-x64`, relative contained Runtime and
  Manifest bindings, and the exact Manifest digest. The selected Runtime
  directory and its Manifest remained below generated Runtime ownership with
  zero reparse boundaries.
- Manifest binding: the canonical schema-v1 Manifest contains `244` sorted,
  unique relative file records. All `244` actual distributed files matched
  their Manifest path, length, and SHA-256; missing, unbound, malformed, and
  mismatched records were all `0`.
- Product boundary: the Manifest binds one `UnityResDB.Sidecar.exe` entry and
  one required Project Service production library. ResDB product executable
  entries were exactly `1`; validation-Harness artifacts and alternate Project
  Service executable/configuration surfaces were `0`.
- Installed verification: the existing production distribution verifier
  exited `0` in approximately `0.4 s`. Its exact command-surface check found
  the three contracted representative help entries and no focused/test entry;
  package version, native SQLite `3.53.3`, dependency, license, native,
  single-entry, and no-Harness checks passed.
- Stability and ownership: the active pointer, Manifest, Sidecar, Project
  Service library, and complete Runtime file metadata binding were unchanged
  across the permitted short-lived checks. Target-associated Unity and
  installed Runtime long-lived process counts were `0` before and after.
- Original Runtime/deployment errors: none. One Verifier-local PowerShell
  expression stopped at parser time with `Missing ')' in method call.` before
  the Manifest traversal/hash check; it made no Runtime change, and the
  corrected bounded read-only check passed.
- `NOT RUN`: restore, build, publish, install, activate, Unity or Unity MCP,
  Service, Worker, Parser/Provider, representative source or `.meta` access,
  prepare, compose, preflight, Stage B, Index, Full Rebuild, tests, or full
  regression.
- Completed: frozen Gate C read-only deployment verification. No Runtime,
  tracked input, protected state, staging, commit, or push was changed.
- Next actor: Planner/User.
- Next action: decide whether to close this deployment task and create a new,
  separately authorized Stage 4A attempt. Do not reuse or retry TASK-013.

## Next

- Actor: Planner/User
- Action: decide whether to close this deployment task and create a new,
  separately authorized Stage 4A attempt. Do not reuse or retry TASK-013.
