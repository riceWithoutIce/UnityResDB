# TASK-019: Runtime observability deployment

## Status

DONE

- Active actor: `Planner`
- Active writer: `none`
- Dispatch: Gate A, the single supported Gate B publication, and Gate C are
  complete with final disposition `PASS`.
- Parent tasks: `TASK-017`, `TASK-018`

## Execution Profiles

- Coder: none
- Verifier: `resdb.verifier.standard`
- Selection reason: this task repeats the already accepted supported Runtime
  publication path with a newly accepted source commit. It performs no source
  implementation and needs only bounded generated-distribution verification.

## Objective

Deploy the production Runtime built from accepted commit
`9e471e784754b4adece0c9c0a0f9efbe49ef9820` into one explicitly selected
representative Unity project through the package-owned supported publisher.
Prove that the newly active Runtime is source-bound to the accepted Stage B
observability implementation while retaining the existing production command
and distribution boundaries.

This task performs deployment only. It does not read representative resources,
run Stage A or Stage B, capture a Dataset Manifest, start an index, or validate
the not-yet-implemented user-facing UI described by TASK-017.

## Local Target Boundary

- The User supplies the selected Unity project root out of band. Do not
  discover, substitute, or persist another target.
- The target project name and physical path are local operational inputs. They
  must not appear in this task card, tracked documentation, source, commit
  messages, or sanitized Result summaries.
- Expected target writes are restricted to the supported generated
  `Library/ResDB` ownership tree.
- Do not run target-project Git/SVN status, diff, history, or broad identity
  scans. The package publisher's project containment checks are authoritative.
- The previously accepted installed Runtime Manifest digest is
  `563225176f680752b8f8755065ceb74759a7187d822ab479744d407a0c14fbf3`.
  Gate A must record the actual pre-deployment active identity and stop as
  `BLOCKED` if it cannot be proven or has drifted from this baseline.

## Frozen Source Boundary

- Source branch: `codex/resdb-development`.
- Source commit:
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820`.
- Perform one scoped source admission check. The package tree used by the
  publisher must have no tracked or staged drift relative to the frozen commit.
  Unrelated protected Fixture, MCP, roadmap, historical-task, and generated
  state outside that package tree is allowed and must remain untouched.
- Record the pre-deployment Project Service production-library digest from the
  existing Runtime Manifest. The new Manifest must bind a different digest for
  that same production library, providing a bounded deployment-change proof.

## Human-Controlled Gates

### Gate A: Close And Admit

1. Ask the User to close the selected representative Unity Editor project.
2. Wait for an explicit confirmation made after this task was created.
3. After confirmation, perform one bounded check for the selected project's
   Unity Editor, Sidecar, Project Service, Worker, MCP bridge, and live leases.
4. Read only the existing active Runtime pointer and its directly selected
   Runtime Manifest to bind the pre-deployment identity and production-library
   digest.

Do not poll, reconnect MCP, stop a process, clear a lease, edit generated state,
or attempt repair. Any matching live process, occupied lease, missing identity,
or baseline drift is `BLOCKED` and returns control to the User.

### Gate B: Publish And Activate Once

Only after Gate A passes, Planner may invoke the package-owned online publisher
exactly once:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1' `
  -ProjectRoot <selected-project-root>
```

Do not pass `-Offline`. The supported publisher owns the complete operation:

1. locked dependency restore through the package toolchain;
2. production self-contained .NET `win-x64` Sidecar publish;
3. production distribution verification;
4. complete `runtime-manifest.json` generation with contained relative paths,
   lengths, and SHA-256 values;
5. stable project-local launcher installation; and
6. atomic `active-runtime.json` publication selecting the verified Runtime.

The publisher recreates its fixed generated Runtime output directory before
activation. The selected project and matching Runtime processes must remain
closed throughout Gate B. This task does not claim zero-downtime replacement or
automatic rollback.

If the command fails, preserve the bounded original error, keep the project
closed, record `FAIL`, and stop. Do not retry, manually copy or edit Runtime
files, change feed/flavor, repair the pointer, or continue to Gate C without a
new User decision.

### Gate C: Read-Only Deployment Verification

After one successful publication, Verifier may inspect only the generated
Runtime boundary:

- active pointer schema, containment, package version, RID, Runtime directory,
  Manifest name, and Manifest SHA-256;
- canonical Manifest shape and binding of every distributed file by relative
  path, length, and SHA-256;
- exactly one production `UnityResDB.Sidecar.exe` entry point and the required
  Project Service production library;
- a new Runtime Manifest digest distinct from the accepted pre-deployment
  digest;
- a Project Service production-library digest distinct from its recorded
  pre-deployment value;
- zero Stable Reader, Provider, Project Service, Sidecar, or observability
  validation-Harness executables, assemblies, runtimeconfig, and deps artifacts;
- exact help/capability exposure of `representative-prepare-manifest`,
  `representative-compose-entry`, and `representative-preflight`, with no
  additional Project Service POC or focused command exposed;
- package version, native SQLite identity/version, dependencies, licenses, and
  all existing production distribution checks; and
- zero matching live Runtime, Service, Worker, and bridge processes after the
  bounded checks.

Short-lived `version`, `native-info`, help, and distribution-verification
processes are allowed. They must not start Unity, MCP, Service, Worker,
Parser/Provider work, representative source access, Dataset capture, or index
work.

Gate C proves that the accepted source was published and activated. Runtime
behavioral proof for the new progress/result receipts remains part of the later
separately authorized Stage B capture.

## Constraints

- Keep all tracked wording generic. Do not record a consumer repository, target
  path, resource name/content/hash, machine/user identity, PID, endpoint, or raw
  local log excerpt.
- Do not launch Unity, create a Unity validation project, use or reconnect Unity
  MCP, or start a background Unity process.
- Do not enumerate or open representative `Assets`, resource files, or `.meta`
  files.
- Do not run Stage A, Stage B, Stage C composition, preflight, Full Rebuild,
  index, query load, Unity tests, or a full regression suite.
- Do not modify package source, contracts, configuration, package/lock/settings,
  bootstrap assets, protected local state, or target project inputs.
- Do not stage, commit, push, branch, clean, or create a worktree as part of the
  deployment or verification.
- Record publisher time separately from admission and verification. Never use
  deployment duration as Dataset capture or index performance evidence.

## Timing And Stop Rules

- Expected publication duration: `<= 10 minutes`.
- If the single publication remains running beyond 10 minutes, notify the User
  once. Do not poll aggressively, start Gate C, launch a second publisher, or
  terminate the process without a new User instruction.
- Gate A admission failure is `BLOCKED`.
- Publisher failure or Gate C evidence failure is `FAIL`.
- No automatic retry, fallback, scope reduction, manual repair, rollback, or
  forced process termination is authorized.

## Acceptance Criteria

- [ ] The User confirms the selected project is closed before publication.
- [ ] One bounded admission check finds no matching live process or occupied
      lease and binds the expected pre-deployment active Runtime identity.
- [ ] HEAD equals the frozen commit and the package publication source tree has
      no tracked or staged drift.
- [ ] The package-owned online `Publish.ps1` runs exactly once and exits `0`.
- [ ] Existing production distribution verification passes without an alternate
      deployment path or manual Runtime edit.
- [ ] The active pointer binds the newly generated canonical Runtime Manifest
      and its exact SHA-256.
- [ ] The new Runtime and Project Service library digests differ from their
      recorded pre-deployment values.
- [ ] Manifest paths, lengths, and SHA-256 values match every distributed file
      and remain below the generated Runtime boundary.
- [ ] The Runtime contains exactly one production Sidecar entry, the production
      Project Service library, and no validation-Harness artifact.
- [ ] Sidecar help exposes exactly the three frozen Stage 4A commands and no
      validation-only command.
- [ ] Native SQLite, dependency, license, package-version, and RID checks pass.
- [ ] No representative source, Unity/MCP, Dataset, Parser, index, test, or full
      regression operation runs.
- [ ] The target remains closed and no matching long-lived Runtime process is
      left after verification.

## Verification

- Gate A: one bounded source, process/lease, active-pointer, and selected
  Manifest admission pass after explicit User confirmation.
- Gate B: one package-owned online publisher invocation only.
- Gate C: reuse the publisher's distribution result, then perform one bounded
  active-pointer/Manifest/file identity pass and one exact command-surface pass.
  Do not rerun restore, build, publish, or broad regression.
- Preserve original failures in a sanitized Result. Do not overwrite an earlier
  attempt; any separately authorized retry must append a new attempt.

## Result

Planner appends one concise sanitized publication Result. Verifier appends one
concise sanitized Gate C Result. Neither Result grants Stage A or Stage B
authorization.

### Planner Publication Result - 2026-09-08

- Verdict: `PASS` for Gate A and the single supported Gate B publication.
- Source binding: branch `codex/resdb-development` and HEAD were exactly
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820`; the package publication source
  tree had no tracked or staged drift before publication and remained clean
  afterward. Unrelated protected local state was not modified or staged.
- Close admission: the User explicitly confirmed that the selected project was
  closed. The corrected bounded process check found zero selected-project Unity,
  Sidecar, Project Service, Worker, or bridge processes. All three existing
  Service, Worker-launch, and Worker lease files were opened exclusively without
  creation and immediately released.
- Pre-deployment identity: the active Runtime Manifest contained `244` files and
  matched the accepted SHA-256
  `563225176f680752b8f8755065ceb74759a7187d822ab479744d407a0c14fbf3`.
  Its production Project Service library SHA-256 was
  `00b23de046e4de13731a9d8bc7078b74708a3ff707ebb8dae1acba7e9443b57e`.
- Publication: the package-owned online `Publish.ps1` ran exactly once. Locked
  restore, production self-contained `win-x64` publish, built-in distribution
  verification, Runtime Manifest generation, launcher installation, and active
  pointer publication exited `0` in `20,561 ms`. No retry, alternate flavor,
  manual copy/edit, repair, or rollback path was used.
- New Runtime identity: the active pointer selects a `244`-file Runtime Manifest
  with SHA-256
  `e828e141302e3266f20e302749e76bf613f7eb520622fdff2cf9df55e44da1ce`,
  and the pointer binds that exact digest. The production Project Service
  library SHA-256 is
  `5a6dd0a70e4f40a9b9fadf455de7388ea905d364282a11262da4fcbd19792b45`;
  both identities differ from their recorded pre-deployment values.
- Built-in distribution evidence: production verification completed, and the
  packaged native SQLite identity reported version `3.53.3`.
- Post-publication boundary: the selected project remained closed and one
  bounded check found zero selected-project long-lived Runtime, Service, Worker,
  or bridge processes.
- Admission-probe corrections retained: the first parallel process query counted
  two short-lived checking shells because their command lines contained the
  local target argument; that result was discarded and the corrected serialized
  query excluded its own process. The first lease helper had a PowerShell array
  construction error and checked `0/0` paths; the corrected bounded helper then
  checked and released the exact three intended leases. Neither probe changed
  target state or accessed representative resources.
- `NOT RUN`: Unity/MCP, representative source or `.meta` enumeration/read,
  Stage A/B/C, Dataset capture, preflight, Service/Worker/Parser workload,
  index, Full Rebuild, tests, full regression, commit, or push.
- Next actor: `resdb.verifier.standard`.
- Next action: perform Gate C only against the newly installed active generated
  Runtime. Do not reopen Unity, read representative resources, rerun the
  publisher, or enter Stage A/B.

## Next

- On `PASS`, Planner records TASK-016 as superseded by the new Runtime identity
  without rewriting its frozen Stage A evidence, then creates a fresh bounded
  Stage 4A attempt bound to the new Runtime Manifest digest.
- The fresh attempt must pass Stage A before the User is asked for a new
  one-time Stage B authorization.
- On `BLOCKED` or `FAIL`, the next actor is the User. Do not deploy again or
  advance into representative resource access without a new decision.

### Verifier Gate C Result - 2026-09-08

- Verdict: `PASS` for the bounded read-only deployment verification. Gate C
  inspected only the active generated Runtime selected by the current pointer;
  it did not rerun restore, build, publication, activation, or distribution
  generation.
- Active identity: the pointer uses schema `1`, package version
  `0.3.0-preview.1`, RID `win-x64`, the contained relative production Runtime
  directory, and `runtime-manifest.json`. Its selected directory and Manifest
  are non-reparse, remain below generated Runtime ownership, and the pointer's
  Manifest digest matches the actual file. The new Manifest digest differs
  from the accepted pre-deployment baseline.
- Manifest and files: the canonical schema-1 Manifest contains `244` unique,
  ordinally sorted relative file entries. The declared set equals the complete
  generated distribution file set excluding the Manifest itself; every file's
  length and SHA-256 match, with no absolute, traversal, undeclared, missing,
  duplicate, or reparse entry.
- Production boundary: exactly one `UnityResDB` executable exists and it is the
  production `UnityResDB.Sidecar.exe` entry point. The Project Service, Stable
  Reader, Unity YAML Provider, Fact Aggregator, and required YAML dependency
  production libraries are each present exactly once. The Project Service
  production-library digest matches the new Manifest and differs from its
  recorded pre-deployment value.
- Harness exclusion: zero Stable Reader, Provider, Project Service, Sidecar, or
  observability validation-Harness artifact was found. No production component
  POC apphost, `.deps.json`, or `.runtimeconfig.json` artifact is present beyond
  the single Sidecar host boundary; distribution dependency metadata contains
  no Harness library or target entry.
- Command surface: bounded Sidecar help exited `0` and exposed exactly
  `representative-prepare-manifest`, `representative-compose-entry`, and
  `representative-preflight` in the frozen order. It exposed no additional
  representative command, `focused-` command, Project Service POC command, or
  Harness command. None of the three Stage 4A commands was executed.
- Version, RID, dependencies, and licenses: Sidecar `version` exited `0` and
  reported `0.3.0-preview.1`. Runtime configuration locks the bundled
  `Microsoft.NETCore.App 10.0.8`; deps lock the expected `win-x64` runtime pack,
  hosting, MCP, YAML, and four production component libraries. Required
  self-contained host files are present. The packaged native SQLite PE is x64;
  bounded `native-info` exited `0`, with both native and query SQLite reporting
  `3.53.3`. All required licenses/notices are present, and every publisher-
  pinned license digest matches. The accepted Gate B built-in production
  distribution verification remains the authoritative complete distribution
  result and was not rerun.
- Source and process closure: HEAD remains the frozen accepted commit; the
  package publication source tree has no tracked or staged drift, and staging
  is empty. The selected project remained closed. The final bounded process
  check found zero matching long-lived Unity, Runtime, Project Service, Worker,
  or bridge process.
- Timing: Gate C remained within its bounded verification window. The Planner's
  separately recorded publication duration remains publication evidence only;
  neither duration is Dataset capture or index performance evidence.
- Original errors: the first local canonical-byte comparison helper used an
  unavailable byte-array `AsSpan` instance call. It changed no state and did
  not interrupt the remaining file-binding checks; the immediately corrected
  bounded comparison used the supported sequence API and passed. Runtime
  `version`, help, and `native-info` all exited `0`; no distribution error was
  observed.
- `NOT RUN`: Unity/MCP, representative `Assets`, resource or `.meta` reads,
  Stage A/B/C operation, Dataset capture, compose, preflight, Service, Worker,
  Parser/Provider work, query load, index, Full Rebuild, tests, and full
  regression. No source, configuration, target input, or generated Runtime was
  modified; no restore/build/publish retry, staging, commit, push, branch,
  clean, or worktree action occurred.
- Completed: TASK-019 Gate C read-only deployment verification completed with
  `PASS`.
- Next actor: `Planner`.
- Next action: record TASK-016 as superseded by the new Runtime identity without
  rewriting its frozen evidence, then create a fresh bounded Stage 4A attempt
  bound to this Runtime. That attempt must pass Stage A before any new one-time
  Stage B authorization is requested.

### Planner Closure - 2026-09-08

- Decision: `PASS`; TASK-019 is complete. The supported publisher installed and
  activated the Runtime built from the frozen source commit, and independent
  Gate C verification closed the generated distribution boundary.
- Accepted Runtime Manifest SHA-256:
  `e828e141302e3266f20e302749e76bf613f7eb520622fdff2cf9df55e44da1ce`.
- Accepted scope: source-bound online publication, active-pointer and complete
  Manifest binding, production dependency/Harness separation, exact three-command
  Stage 4A surface, bundled native SQLite identity, and zero residual long-lived
  selected-project process.
- Explicit boundary: this closure does not authorize representative resource
  enumeration or reads, Stage A/B/C execution, Dataset capture, composition,
  preflight, Service/Worker/Parser work, index, or Full Rebuild.
- TASK-016 is superseded because its immutable Stage A evidence and proposed
  Stage B operation are bound to the previous Runtime Manifest identity.
- Next actor: `User` and `Planner`.
- Next action: align and create one fresh bounded Stage 4A attempt bound to the
  accepted Runtime Manifest. That attempt must complete Stage A before requesting
  a new one-time Stage B authorization.
