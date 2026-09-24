# TASK-046: Representative Runtime refresh

## Status

DONE

- Parent tasks: `TASK-043`, `TASK-044`, `TASK-045`
- Final actor: `resdb.verifier.deep`
- Final writer: `planner`

## Objective

Publish and activate the current accepted production Runtime in the selected
representative Unity project so the next Full Rebuild acceptance exercises the
TASK-044 Worker terminal-convergence repair and the current production path.

## Scope

- One bounded closed-project process and lease admission check.
- One invocation of the package-owned online `Publish.ps1` path.
- Read-only verification of the installed active pointer, Runtime manifest,
  distributed file identities, and absence of matching long-lived processes.
- No source implementation work and no Full Rebuild execution.

## Constraints

- The selected project root is a local operational input. Do not write its
  physical path, project-specific identifiers, process IDs, or private data
  into this tracked card.
- Unity must remain closed throughout publication and verification.
- Do not start Unity, Unity MCP, Project Service, Worker, Index, Dataset
  capture, or Full Rebuild.
- Do not enumerate or read project Assets or `.meta` content.
- Do not manually copy or edit Runtime files. The supported publisher owns all
  writes below the generated `Library/ResDB/runtime` boundary.
- Invoke the publisher at most once. On failure, preserve the original error
  and stop without retry or pointer repair.
- Do not stage, commit, or push. VCS state is not an admission gate.

## Acceptance Criteria

- [ ] The selected Unity project is closed and no matching Runtime, Service,
      Worker, MCP bridge, or live lease remains at admission.
- [ ] The package-owned online publisher exits successfully exactly once.
- [ ] Production distribution verification passes without Harness artifacts.
- [ ] The canonical Runtime manifest binds all installed files and the active
      pointer atomically selects that manifest.
- [ ] No matching long-lived Runtime process remains after verification.
- [ ] No Unity, MCP, source scan, Index, or Full Rebuild operation occurs.

## Verification

- Gate A: one bounded process/lease check.
- Gate B: one `Publish.ps1` invocation with the selected project root.
- Gate C: bounded active-pointer/manifest/file identity verification; reuse the
  publisher distribution check and do not republish.
- Expected duration: at most ten minutes. Do not retry on failure.

## Next

- Actor: User
- Action: open the selected Unity project for a separately authorized TASK-043
  admission pass; do not trigger Full Rebuild before admission succeeds.
- Gate: refreshed production Runtime accepted by Gate C.
- Dispatch status: `ready_for_task043_admission`

## Planner Result - 2026-09-19 (attempt-1, restore-blocked)

- Gate A: `PASS`. The User confirmed the selected Unity project was closed.
  A bounded attribution check found no matching Unity or UnityResDB Sidecar
  process. The retained Service owner was non-live and declared `stopped`; the
  Service, Worker-launch, and Worker lease files were each available for an
  exclusive non-creating check.
- Gate B: `BLOCKED`. The package-owned online publisher was invoked exactly
  once and stopped during its initial locked restore, before Runtime output was
  recreated or the active pointer was replaced.
- Original error: `NU1004`. `UnityResDB.UnityYamlProvider.Poc` currently has no
  project RuntimeIdentifier while its lock file records `win-x64`; locked mode
  therefore rejected the inconsistent restore graph. The publisher exited `1`.
- Preservation check: the pre-existing active pointer still selects the same
  contained Runtime and its declared manifest digest still matches the actual
  manifest. The active pointer and selected entry point retain their prior
  modification times. No matching long-lived selected-project Sidecar process
  remains.
- `NOT RUN`: production publish, distribution verification, Runtime manifest
  generation, active-pointer replacement, Gate C review, Unity, Unity MCP,
  Project Service, Worker, Index, Full Rebuild, and resource reads.
- No retry, `--force-evaluate`, manual Runtime copy, pointer repair, VCS
  operation, or cleanup was performed.
- `next_handoff`: User/Planner must decide whether to authorize a separately
  bounded restore/lock-graph repair. Only after that repair passes may a new
  Runtime publication attempt be authorized. `dispatch_status:
  pending_user_decision`.

## Planner Authorization - 2026-09-19 (attempt-2)

- TASK-047 normalized the ordinary and production Runtime Provider lock graphs,
  and its frozen-scope Verifier result is `PASS` with no findings.
- User authorized one new package-owned Runtime publication attempt.
- The attempt must repeat bounded closed-project process/lease admission, invoke
  `Publish.ps1` exactly once, and stop on its first failure without retry or
  manual repair.
- `dispatch_status`: `deployment_in_progress`.

## Planner Publication Result - 2026-09-19 (attempt-2)

- Gate A: `PASS`. The selected Unity project remained closed; no matching
  Unity or UnityResDB Sidecar process was present, and the Service,
  Worker-launch, and Worker leases were each available.
- Gate B: `PASS`. After TASK-047 normalized the lock contexts, the
  package-owned online `Publish.ps1` entry was invoked exactly once and exited
  `0` in approximately 17 seconds.
- The supported publisher completed locked restore, production self-contained
  `win-x64` publish, production distribution verification, Runtime manifest
  generation, project-local launcher installation, and atomic active-pointer
  publication without a retry or alternate path.
- Native SQLite validation reported version `3.53.3`. The generated Runtime
  manifest SHA-256 is
  `f2002fe44f04730562b74a48302329291c01c3d404880283b3971e5b8aeb9cb0`.
- `NOT RUN`: Unity, Unity MCP, Project Service, Worker, Index, Full Rebuild,
  Dataset/resource reads, and performance acceptance.
- No manual Runtime copy/edit, pointer repair, VCS operation, or external
  process cleanup occurred.
- `next_handoff`: `resdb.verifier.deep` performs read-only Gate C deployment
  verification. `dispatch_status: handoff_ready`.

## Verifier Result - 2026-09-19 (attempt-2, Gate C)

- `verifier`: `resdb.verifier.deep`
- `verdict`: `PASS`
- `active_runtime`: PASS. The active document uses schema version `1`, package
  version `0.3.0-preview.1`, and RID `win-x64`. Its selected Runtime and
  manifest resolve beneath the generated Runtime boundary without path escape.
- `manifest_binding`: PASS. The selected manifest uses schema version `1`,
  package version `0.3.0-preview.1`, RID `win-x64`, and production entry point
  `UnityResDB.Sidecar.exe`. Its SHA-256 is exactly
  `f2002fe44f04730562b74a48302329291c01c3d404880283b3971e5b8aeb9cb0`,
  matching the active document and the Planner publication result.
- `distribution_integrity`: PASS. All `244/244` declared entries were checked
  for contained relative path, presence, non-reparse file identity, exact
  length, and SHA-256. The actual Runtime file set also contains exactly `244`
  non-manifest files, with no undeclared file. Exactly one production Sidecar
  entry is present.
- `production_boundary`: PASS. The distribution contains the required
  Project Service, Stable Reader, Unity YAML Provider, and Fact Aggregator
  assemblies. No Harness/test artifact name and no Harness/test dependency
  reference is present in the production dependency graph.
- `native_and_launcher`: PASS. A bounded short-lived `version` command exited
  `0` and reported the expected package version. A bounded short-lived
  `native-info` command exited `0`; both raw and query SQLite versions are
  `3.53.3`. The installed project-local launcher exists and its SHA-256 matches
  the tracked launcher.
- `task044_binding`: PASS. The installed Project Service assembly SHA-256 is
  `94955bdb1a8d4509228b20e0426e01446adabf4cef5ac75fe302b22c8330a69c`,
  exactly matching the current production publish artifact. The assembly
  contains all three TASK-044 implementation markers for the external Worker
  process probe and terminal observation path; the corresponding current
  source remains bound to the previously accepted TASK-044 snapshot.
- `process_boundary`: PASS. After the short-lived checks exited, no matching
  long-lived selected Runtime, Project Service, Worker, or bridge process was
  found.
- `findings`: none within Gate C's frozen deployment scope.
- `sanitization`: this Result intentionally omits the selected project's
  physical path, project/instance identifiers, process IDs, machine identity,
  and user identity.
- `NOT RUN`: no republish, restore, build, Unity, Unity MCP/CLI, long-lived
  Project Service, Worker, Index, Dataset/resource read, Assets/`.meta` read,
  Full Rebuild, TASK-043 evidence operation, cleanup, or VCS write.
- `remaining_risks`: this PASS proves the installed production distribution
  and TASK-044 artifact binding only. It does not prove live service/Worker
  convergence, real-resource correctness, Full Rebuild completion, or the
  ten-minute performance target.
- `next_handoff`: `owner=Planner`; `action=record TASK-046 PASS/DONE and decide
  whether to authorize the next TASK-043 representative Full Rebuild attempt`;
  `gate=Runtime deployment Gate C accepted`; `dispatch_status=ready_for_planner`.
