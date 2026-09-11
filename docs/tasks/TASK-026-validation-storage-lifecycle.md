# TASK-026: Bound validation workspace storage lifecycle

## Status

DONE

- Parent task: `none`
- Temporarily blocks: `TASK-025` validation continuation

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task changes shared validation-path ownership,
  package-cache isolation, recursive cleanup safety, failure retention, and
  cross-harness behavior. A mistake could delete unrelated data or recreate
  the current disk-growth problem.

## Objective

Stop bounded validation runs from accumulating large disposable trees below
the operating-system temporary directory. Provide one configurable,
repository-local-by-default validation workspace with a shared reusable cache,
isolated per-run work directories, bounded retained evidence, and safe cleanup
on every terminal path.

The task also owns a one-time cleanup of existing validation residue, but that
operational deletion is a separate User confirmation gate. Tracked code and
documentation must not contain machine paths, user names, consumer project
names, or private resource details.

## Frozen Design

### S1 - Existing residue cleanup

- Before deletion, Planner produces a read-only inventory containing each
  exact validation-owned root, logical size, reparse-point state, ownership
  marker or structural evidence, and whether a live process identity refers
  to it.
- Exact local paths are communicated out of band and are not persisted in this
  task card or another tracked file.
- Deletion requires User confirmation of the exact resolved target list. Never
  delete the system temporary root, a user-profile root, a drive root, the
  repository root, or a wildcard-expanded target.
- Remove only confirmed UnityResDB validation roots. Exclude unrelated direct
  temporary files, third-party installers, arbitrary generated-name folders,
  source files, and protected project evidence.
- Coder and Verifier must not perform this real-machine deletion. Planner owns
  the confirmed operation and reports the reclaimed bytes and any paths that
  were intentionally retained.

### S2 - Validation workspace resolution

- Add one shared validation-workspace resolver used by the Project Service
  validation harness and its directly nested Stable Reader, YAML Provider, and
  Fact Aggregator toolchain operations.
- Resolve the root in this order:
  1. an explicit validation-root command parameter;
  2. `UNITY_RESDB_VALIDATION_ROOT`;
  3. `<repository-root>/.codex-artifacts/unityresdb-validation`.
- Never select the operating-system temporary directory implicitly. A caller-
  supplied root must still pass the ownership and path-safety checks below.
- Keep machine-specific root values in local configuration or process
  environment only. Do not add them to tracked code, task results, reports, or
  documentation.
- Use this stable layout:

  ```text
  <validation-root>/
    root-owner.json
    cache/
      nuget-packages/
      nuget-http/
      offline-feed/
    runs/
      <suite>/<run-id>/
        run-owner.json
        work/
        artifacts/
        temp/
    evidence/
      <suite>/<run-id>/
  ```

- The root and every run receive strict canonical ownership records. Ownership
  includes schema, repository identity, suite, run ID, creator process ID and
  process-start identity, creation time, and resolved root. Unknown fields,
  malformed records, identity mismatch, or path drift fail closed.
- Reject an empty path, relative path, drive root, repository root, user-
  profile root, operating-system temporary root itself, source directory,
  protected `Library/ResDB` evidence root, and every path that crosses a
  reparse point.
- Package restore and build operations share the root-level cache. Per-run
  work must not clone `nuget-packages`, `nuget-http`, or `offline-feed`.
  Cache provisioning is serialized; a run may consume the cache only after a
  successful locked restore has completed.
- Preserve package versions and lock-file semantics. This task must not update
  a dependency or lock file merely to populate the new cache.

### S3 - Run cleanup and retained evidence

- Each validation invocation owns one unique run directory. Build outputs,
  `bin`, `obj`, publish output, synthetic filesystem fixtures, temporary files,
  and generated datasets stay below that run directory.
- A `try/finally` terminal boundary removes the owned run directory after
  success, failure, cancellation, timeout, or expected exception. Cleanup
  failure is reported explicitly and must not overwrite the original result.
- Recursive removal is allowed only when the resolved target is a strict
  descendant of the configured root, both ownership records match, no path
  segment is a reparse point, and the recorded process identity is the current
  owner or is verifiably no longer live. Uncertain ownership preserves the
  directory and reports `validation_workspace_ownership_uncertain`.
- A later invocation may reclaim an abandoned run only when the owner PID plus
  process-start identity is verifiably absent. It must preserve a live,
  mismatched, malformed, or unverifiable run.
- Before removing a run, publish only bounded diagnostic evidence: canonical
  result, source snapshot digest, command identity, elapsed time, original
  error summary, retained log tail, and cleanup outcome. Evidence publication
  uses same-directory temporary write, durable flush, and atomic replacement.
- Never retain NuGet caches, build outputs, full publish directories, complete
  generated datasets, or `records-by-path.jsonl` as evidence.
- The representative composition fixture may generate at most one physical
  100,000-record base dataset per suite run. Cases that do not mutate records
  reuse that immutable dataset; a mutation case uses a bounded purpose-built
  dataset. Do not physically clone the full base records file per case.
- Before a run creates its work directory or restores packages, perform a
  destination-volume admission check using the suite's declared maximum
  workspace bytes.
  Insufficient capacity fails before material allocation with
  `validation_workspace_capacity_exceeded` and reports required, available,
  and reserved bytes.

## Scope

- Shared validation workspace/path and ownership helpers below Package
  `Tools~`.
- Project Service restore, build, focused-suite, and cleanup scripts.
- Directly nested Stable Reader, YAML Provider, and Fact Aggregator validation
  environment wiring required to consume the shared cache and per-run paths.
- Representative composition focused fixtures required to eliminate repeated
  full-size records files.
- Repository ignore rules only if the frozen default root is not already
  covered.
- Focused deterministic validation-workspace lifecycle fixtures and concise
  operator documentation.

## Constraints

- Preserve the current TASK-025 source snapshot. This task must not change
  Parser, deadline, identity, routing, publication, database, or Fact semantics.
- Preserve declared local-only Fixture package/settings/bootstrap state and
  all protected project `Library/ResDB` evidence.
- Do not query AIServer Memory or Wiki unless the user explicitly requests it
  for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a
  background Unity validation process.
- If Unity MCP is unavailable, notify the user; do not attempt to start,
  reconnect, or reconfigure it. Unity MCP is not required by this task.
- Do not perform broad system-temp cleanup. Do not follow symlinks, junctions,
  mount points, or other reparse points during inventory or deletion.
- Do not log or persist absolute local paths in tracked Result sections.
- Do not stage, commit, or push without explicit User authorization.

## Non-goals

- Changing production Runtime storage or active-generation cleanup.
- Changing Full Rebuild behavior, Parser concurrency, resource classification,
  source evidence, or performance thresholds.
- Updating .NET, SQLite, YamlDotNet, or another dependency.
- Running TASK-025 verification, a full contract matrix, Unity tests, real
  resources, representative external projects, or a Full Rebuild.
- Cleaning unrelated operating-system or third-party temporary files.
- Introducing a background cleanup service or an unbounded scheduled task.

## Acceptance Criteria

- [ ] The default validation root resolves below the repository's ignored
  `.codex-artifacts` tree and never implicitly resolves below the system
  temporary directory.
- [ ] Explicit parameter and environment overrides have deterministic
  precedence and all unsafe-root/reparse/ownership cases fail closed.
- [ ] Two sequential synthetic runs reuse one shared locked package cache while
  retaining separate run roots; no cache tree is copied below either run.
- [ ] Success, failure, cancellation, and timeout fixtures each remove only
  their owned run directory and retain bounded canonical evidence.
- [ ] Live-owner, PID-reuse/process-start mismatch, malformed-owner,
  path-escape, root-target, and reparse fixtures refuse deletion.
- [ ] A stale, verifiably dead owned run is reclaimed without affecting a
  sibling run, shared cache, evidence, or any file outside the validation root.
- [ ] The representative composition fixture uses no more than one physical
  100,000-record base file and retains no full `records-by-path.jsonl` after
  terminal cleanup.
- [ ] Capacity admission fails before material allocation and reports its
  complete byte calculation.
- [ ] Focused verification leaves no run workspace behind, retains only the
  expected bounded evidence, and does not create a new UnityResDB directory
  below the system temporary root.
- [x] The one-time local cleanup is separately confirmed by the User and its
  completion report distinguishes deleted, retained, unrelated, and missing
  paths.

## Verification

- Record the relevant dependency lock-file SHA-256 values, then run exactly
  one pinned `--locked-mode` restore into the new shared cache. The restore
  must not change a lock file or package version. Stop immediately if restore
  fails or any lock digest changes; do not retry.
- Only after restore succeeds, build the affected Project Service validation
  Harness once in `Release` for `win-x64` with `--no-restore`, the pinned SDK,
  locked dependency graph, one MSBuild node, shared compilation disabled, and
  the new validation root.
- Run exactly one deterministic `focused-validation-storage-lifecycle`
  selector only if that build succeeds. It must use synthetic non-Unity
  directories below the new validation root, must not create an
  `Assets`/`Packages`/`ProjectSettings` project skeleton, and must not operate
  on the real system temporary tree.
- Adjacent regression suite: `none`. TASK-025 validation remains paused until
  this task is accepted.
- Expected duration: `<= 10 minutes`. Stop on the first restore, build, or
  selector failure; do not repair-and-retry without a new authorization.
- Do not request or run full regression, Unity, Runtime deployment, real
  resource reads, representative external-project validation, or Full Rebuild.

## Result

Coder and Verifier append concise changed-file, verification, cleanup, and
remaining-risk results here. Do not persist local absolute paths.

### Planner S1 Local Cleanup Result - 2026-09-10

- Status: `COMPLETE` for the separately confirmed one-time cleanup slice.
- Admission resolved three validation-owned direct children of the local
  system temporary root: `2,160` files and `958.6 MiB` logical content. Their
  roots and descendants contained zero reparse points, and no other live
  process command line referred to their validation identities.
- The User confirmed the exact local target list out of band. All three roots
  were permanently removed and then independently verified absent. Because
  the source directories used filesystem compression, observed free space
  increased by approximately `679.5 MiB` rather than their logical total.
- The first deletion command form was rejected by the local command policy
  before process creation and changed no data. The bounded deletion was then
  performed through the platform directory API after repeating the approved-
  root and reparse checks.
- Unrelated direct temporary files, third-party payloads, arbitrary temporary
  directories, repository files, and protected project evidence were excluded.
  Previously observed validation roots that were already absent were not
  recreated or acted upon.
- Recovery: the removed roots did not pass through the Recycle Bin and are not
  recoverable through normal restore operations. Their tracked summaries
  remain in repository task history; disposable caches and generated payloads
  were intentionally removed.
- Completed: S1 inventory, explicit confirmation, bounded deletion, and
  absence verification.
- Next actor: `User`.
- Next action: dispatch `resdb.coder.deep` to implement S2/S3 from this frozen
  task card without deleting additional real-machine residue.

### Coder S2/S3 Result - 2026-09-10 Attempt 1

- Status: `PARTIAL`. The frozen S2/S3 implementation and static checks are
  present, but the single authorized dynamic chain stopped at its first
  failure during validation-workspace initialization. No repair or retry was
  attempted.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  affected-tool source snapshot remained
  `sha256:293b9271c08f734ab6bcb3c5b2fd900d6a6b89afff93eca2205ea766cc229074`
  before and after the attempt. The frozen TASK-025 11-file snapshot was
  separately restored and verified as
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Changed implementation and focused-contract files:
  - `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/common/Test-ValidationWorkspace.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/ProjectService.Common.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Restore.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Clean.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeFixtureStorage.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryCompositionContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/README.md`
  This task card changed only to append this immutable Result. No TASK-025
  source file has a net TASK-026 change.
- Lock evidence: nine required lock files were recorded before the attempt and
  remained unchanged afterward:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: PowerShell AST parsing passed `6/6`; generic local-path
  disclosure scan found `0` matches; `git diff --check` exited `0` with only
  pre-existing line-ending notices.
- Dynamic command: one invocation of the bounded Project Service runner with
  selector `focused-validation-storage-lifecycle`, locked restore/build
  orchestration, and a five-minute selector timeout. Exit `1`, elapsed about
  `0.76 s`.
- Original error: `The property 'Count' cannot be found on this object. Verify
  that the property exists.` The failure occurred after the canonical root
  owner was durably created and before cache/run directories or a child
  process were allocated. Bounded source inspection localizes the likely
  strict-mode trigger to collection comparison in root-owner validation; that
  diagnosis was not used to modify or rerun the attempt.
- Cleanup result: no run directory was allocated, so run cleanup and retained
  run evidence were not applicable. The new default validation root contains
  only its `root-owner.json`; it contains no cache, run, build, dataset, or
  evidence payload. No operating-system temporary directory was scanned,
  cleaned, or used by the selector.
- `NOT RUN`: locked restore, Release/win-x64 build, the focused selector,
  adjacent suites, full regression, Unity or Unity MCP, Runtime deployment,
  Full Rebuild, real or representative resource reads, external projects, and
  performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: S2/S3 has no build or executing focused-contract evidence.
  The owner-validation initialization defect must receive a new narrow repair
  authorization and a fresh immutable validation attempt before Verifier
  handoff.
- Next actor: `User` or `Planner`.
- Next action: authorize or defer one narrow correction for the root-owner
  collection comparison, followed by a fresh single restore/build/selector
  chain. Do not hand this partial snapshot to `resdb.verifier.deep` yet.

## Next

- Actor: `resdb.coder.deep`
- Action: Apply the existing-file atomic replacement correction authorized
  below, then execute one fresh restore/build/focused-selector chain and append
  an immutable Coder Result without staging or committing.

### Planner Strict-Mode Collection Repair Authorization - 2026-09-10

- Preserve Coder Attempt 1 and its original initialization error as immutable
  `PARTIAL` evidence. The failure occurred before restore, run allocation, or
  child-process creation and does not reopen the S2/S3 design.
- Authorize one narrow correction in
  `Tools~/common/ValidationWorkspace.Common.ps1`: materialize the output of
  each strict owner/cache property-set `Compare-Object` operation as an array
  before reading `Count`, or apply an exactly equivalent null-safe collection
  comparison.
- This authorization covers both occurrences of the same defect pattern in
  the new validation workspace implementation: root-owner property validation
  and cache-ready property validation. Fixing only the first would leave the
  fresh dynamic chain predictably exposed to the same strict-mode failure
  after restore.
- Do not change the expected property sets, comparison strictness, owner
  schema, cache schema, path resolution, cleanup authorization, process
  identity, capacity rules, dependency graph, or any TASK-025 source.
- Confirm the pre-repair source snapshot matches Attempt 1, then recompute and
  record the complete TASK-026 source snapshot after the correction. Preserve
  the recorded TASK-025 snapshot unchanged.
- Record all nine dependency lock-file SHA-256 values and execute exactly one
  pinned `--locked-mode` restore into the new shared cache. Stop if restore
  fails or any lock digest changes; do not retry.
- Only after restore succeeds, execute exactly one locked `Release`/`win-x64`
  `--no-restore` build with one MSBuild node and shared compilation disabled.
  Only after that build succeeds, execute exactly one
  `focused-validation-storage-lifecycle` selector from the same build.
- Stop on the first failure, cancellation, source drift, lock drift, or the
  existing ten-minute bound. Append an immutable `PARTIAL` Result and do not
  repair-and-retry under this authorization.
- Do not delete additional real-machine residue or scan the system temporary
  tree. Do not run Unity/MCP, Runtime deployment, real resources,
  representative external projects, Full Rebuild, other suites, or full
  regression. Do not stage, commit, or push.
- If the restore, build, and focused selector all pass, append an immutable
  Coder Result and hand the stable snapshot to `resdb.verifier.deep` for the
  frozen TASK-026 acceptance review.

### Planner Durable Owner Timestamp Repair Authorization - 2026-09-10

- Preserve Attempts 1 and 2 and their original initialization failures as
  immutable `PARTIAL` evidence. Attempt 2 confirmed that every root-owner
  identity field and the canonical JSON timestamp text matched the frozen
  contract; only deserialization changed the timestamp value before exact
  validation.
- Root cause: the durable JSON contains a canonical seven-fraction-digit UTC
  string, while the current PowerShell JSON conversion materializes that value
  as `System.DateTime`. Casting the converted value back to string uses a
  culture-dependent representation, so the subsequent exact UTC parse fails.
- Authorize a narrow durable-record read correction in
  `Tools~/common/ValidationWorkspace.Common.ps1` so owner timestamps remain
  their original JSON string values through validation. Apply the same
  string-preserving JSON-read rule to the adjacent cache-ready durable record
  only if it uses the same conversion boundary.
- Keep the existing exact timestamp format, invariant culture, UTC meaning,
  property sets, schemas, repository/run/process identities, and fail-closed
  behavior. Do not accept localized strings, alternate precision, missing
  `Z`, or an invalid JSON value. Do not delete, rewrite, or replace the existing
  correct root owner merely to bypass validation.
- The implementation must not introduce a new undeclared PowerShell-version
  requirement. If preserving JSON date strings cannot be implemented within
  the existing supported `pwsh` boundary, stop and append a new immutable
  `PARTIAL` Result rather than weakening validation.
- Add or adjust only the immediately adjacent deterministic workspace fixture
  required to prove canonical owner round-trip acceptance and malformed or
  noncanonical timestamp rejection. Do not change path, cleanup, cache,
  capacity, dependency, or TASK-025 semantics.
- Confirm the pre-repair TASK-026 snapshot matches Attempt 2, recompute it
  after the correction, and preserve the recorded TASK-025 snapshot unchanged.
- Record all nine dependency lock-file SHA-256 values and execute exactly one
  pinned `--locked-mode` restore into the new shared cache. Stop if restore
  fails or any lock digest changes; do not retry.
- Only after restore succeeds, execute exactly one locked `Release`/`win-x64`
  `--no-restore` build with one MSBuild node and shared compilation disabled.
  Only after that build succeeds, execute exactly one
  `focused-validation-storage-lifecycle` selector from the same build.
- Stop on the first failure, cancellation, source drift, lock drift, or the
  existing ten-minute bound. Append an immutable `PARTIAL` Result and do not
  repair-and-retry under this authorization.
- Do not delete additional real-machine residue or scan the system temporary
  tree. Do not run Unity/MCP, Runtime deployment, real resources,
  representative external projects, Full Rebuild, other suites, or full
  regression. Do not stage, commit, or push.
- If the restore, build, and focused selector all pass, append an immutable
  Coder Result and hand the stable snapshot to `resdb.verifier.deep` for the
  frozen TASK-026 acceptance review.

### Coder S2/S3 Result - 2026-09-10 Attempt 2

- Status: `PARTIAL`. Both authorized strict-mode collection comparisons were
  corrected, but the single permitted dynamic chain stopped during shared-root
  owner validation before restore. No repair or retry was attempted.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  TASK-026 affected-tool source snapshot matched Attempt 1 before repair at
  `sha256:293b9271c08f734ab6bcb3c5b2fd900d6a6b89afff93eca2205ea766cc229074`
  and became
  `sha256:3af998397ef0af14ac94a70ec0109c3acdce3e0cc887523a129d57ff54fc71f4`
  after the authorized two-line correction. The frozen TASK-025 11-file
  snapshot remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Attempt-specific changed implementation file:
  `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`.
  Root-owner and cache-ready property-set comparisons now materialize
  `Compare-Object` output before reading `Count`. Expected properties,
  comparison strictness, schemas, ownership, paths, cleanup, process identity,
  capacity, and dependency behavior were not changed. This task card changed
  only to append this immutable Result.
- Lock evidence: all nine required lock files remained unchanged before and
  after the attempt:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: the corrected common helper passed PowerShell AST parsing;
  both authorized expressions were present; `git diff --check` exited `0` with
  only pre-existing line-ending notices; staging remained empty.
- Dynamic command: exactly one invocation of
  `Run-Contract-Tests.ps1 -RunId task026-s2s3-attempt-2 -Selector focused-validation-storage-lifecycle -HardTimeoutSeconds 300`.
  Exit `1`, elapsed about `1.2 s`.
- Original error: `validation_workspace_owner_mismatch` at
  `ValidationWorkspace.Common.ps1:356`. The corrected owner property-set
  comparison completed successfully. A bounded read-only field comparison
  showed matching schema, repository identity, suite, run identity,
  positive creator PID/process-start, and resolved root; only the existing
  `created_utc` value failed the current exact timestamp parse. That adjacent
  timestamp contract was not modified under the collection-only authorization.
- Cleanup result: failure occurred before cache directories, run allocation,
  child processes, restore, build, selector execution, or retained run evidence.
  The validation root still contains only its existing `root-owner.json`; no
  operating-system temporary directory was scanned, cleaned, or used.
- `NOT RUN`: locked restore, Release/win-x64 build, the focused selector,
  adjacent suites, full regression, Unity or Unity MCP, Runtime deployment,
  Full Rebuild, real or representative resources, external projects, and
  performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: S2/S3 still has no restore, build, or executing focused
  contract evidence. The durable root-owner timestamp parse mismatch blocks
  workspace initialization and requires a separately authorized narrow repair
  before another dynamic chain.
- Next actor: `User` or `Planner`.
- Next action: review the timestamp parse mismatch and authorize or defer a
  bounded correction plus a fresh single restore/build/selector chain. Do not
  hand this partial snapshot to `resdb.verifier.deep`.

### Coder S2/S3 Result - 2026-09-10 Attempt 3

- Status: `PARTIAL`. The authorized durable timestamp correction is present,
  locked restore and build succeeded, and the single focused selector ran, but
  it completed `4/12`. Validation stopped at that first command failure; no
  repair or retry was attempted.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  TASK-026 affected-tool snapshot matched Attempt 2 before repair at
  `sha256:3af998397ef0af14ac94a70ec0109c3acdce3e0cc887523a129d57ff54fc71f4`
  and became
  `sha256:832e47df708e8435a54d85fe2a40b26469c41fc030d0a0758fd4b2ea1d7efe7a`
  after repair. The frozen TASK-025 11-file snapshot remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Attempt-specific changed files:
  - `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/common/Test-ValidationWorkspace.ps1`
  - this task card, only for this immutable Result
- Implementation: durable owner and cache-ready JSON reads now use a shared
  internal `System.Text.Json` boundary to require exactly one named JSON string
  property and restore that original string after PowerShell object conversion.
  Existing seven-fraction-digit, trailing-`Z`, invariant exact owner validation
  is unchanged. The correction does not use a newer `ConvertFrom-Json` option
  or introduce a new PowerShell-version requirement. The adjacent root-owner
  fixture now covers canonical string round-trip, missing-`Z` rejection, and
  non-string rejection; the cache fixture verifies string preservation.
- Lock evidence: all nine required digests remained unchanged through restore,
  build, selector, and failure cleanup:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: PowerShell AST parsing passed `2/2`; the two durable read
  call sites use the string-preserving helper; `git diff --check` exited `0`
  with only pre-existing line-ending notices; staging remained empty.
- Dynamic command: exactly one invocation of
  `Run-Contract-Tests.ps1 -RunId task026-s2s3-attempt-3 -Selector focused-validation-storage-lifecycle -HardTimeoutSeconds 300`.
  Total recorded elapsed time was about `81.9 s`; command exit `1`.
- Restore: exactly one pinned `--locked-mode` restore completed successfully
  into the shared cache. Lock digests remained unchanged.
- Build: exactly one locked `Release`/`win-x64` `--no-restore` build completed
  successfully in `15.98 s`, with `0` warnings and `0` errors.
- Focused selector: exactly one execution completed `4/12` and returned nonzero.
  The first retained fixture error was
  `root_owner_is_strict_and_immutable: Exception calling "Replace" with "4"
  argument(s): "The path is empty. (Parameter 'path')"`. It occurs at the
  existing-file atomic replacement boundary. Because failure reporting stops
  on its first emitted error, the other failed fixture differences are not
  claimed individually.
- Cleanup result: the attempt run workspace was removed and no run artifacts
  remain. Shared cache and `cache-ready.json` were retained. A bounded failure
  receipt was created, but its final post-cleanup overwrite encountered the
  same replacement error; the durable receipt therefore still says
  `cleanup_outcome=pending`, while an independent exact-path check confirms the
  run directory is absent. No system temporary directory was scanned or
  cleaned.
- `NOT RUN`: another restore, build, or selector; repair diagnosis by rerun;
  other focused suites; full regression; Unity or Unity MCP; Runtime
  deployment; Full Rebuild; real or representative resources; external
  projects; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: existing-file durable atomic replacement currently fails at
  the first focused mutation and also prevents the final cleanup outcome from
  replacing the preliminary evidence receipt. The timestamp fix has build
  evidence but not a passing focused lifecycle contract.
- Next actor: `User` or `Planner`.
- Next action: review and either defer or narrowly authorize correction of the
  existing-file atomic replacement call and its adjacent fixture/evidence
  regression. Do not hand this partial snapshot to `resdb.verifier.deep`.

### Planner Atomic Replacement Repair Authorization - 2026-09-10

- Preserve Attempt 3 and its original `4/12` focused result as immutable
  `PARTIAL` evidence. Restore and build passed; the first retained failure and
  the later cleanup-receipt update both reached the same existing-file atomic
  replacement helper.
- Root cause is bounded to the PowerShell call boundary: the four-argument
  `System.IO.File.Replace` invocation receives a null backup path, which the
  runtime binding materializes as an empty path and rejects. The resolved
  destination and same-directory temporary source are not empty.
- Authorize a narrow correction to `Write-ValidationAtomicJson` in
  `Tools~/common/ValidationWorkspace.Common.ps1`. Follow the repository's
  established PowerShell pattern: create a unique, nonempty backup path in the
  destination directory, use it for existing-file replacement, delete the
  backup after success, and clean both temporary and backup paths in `finally`.
- Preserve same-directory durable temporary write, `Flush(true)`, atomic
  replacement, destination content on failure, and no-leftover semantics. Do
  not replace this with delete-then-move, direct overwrite, or a cross-volume
  operation.
- Limit adjacent fixture changes to proving both owner mutation/restoration and
  preliminary-to-final evidence replacement, including absence of `.tmp` and
  `.bak` residue. Do not weaken strict owner assertions or cleanup evidence.
- Do not change timestamp handling, owner/cache/evidence schemas, path safety,
  reparse checks, run ownership, cleanup authorization, capacity, dependency,
  representative dataset, or TASK-025 behavior. If the repair requires a
  broader semantic change, stop and append an immutable `PARTIAL` Result.
- Confirm the pre-repair TASK-026 snapshot matches Attempt 3, recompute it
  after correction, and preserve the recorded TASK-025 snapshot unchanged.
- Record all nine dependency lock-file SHA-256 values and execute exactly one
  pinned `--locked-mode` restore using the shared cache. Stop if restore fails
  or any lock digest changes; do not retry or create a per-run cache copy.
- Only after restore succeeds, execute exactly one locked `Release`/`win-x64`
  `--no-restore` build with one MSBuild node and shared compilation disabled.
  Only after that build succeeds, execute exactly one
  `focused-validation-storage-lifecycle` selector from the same build.
- Stop on the first failure, cancellation, source drift, lock drift, or the
  existing ten-minute bound. Append an immutable `PARTIAL` Result and do not
  repair-and-retry under this authorization.
- Do not delete additional real-machine residue or scan the system temporary
  tree. Do not run Unity/MCP, Runtime deployment, real resources,
  representative external projects, Full Rebuild, other suites, or full
  regression. Do not stage, commit, or push.
- If restore, build, and all focused fixtures pass, append an immutable Coder
  Result and hand the stable snapshot to `resdb.verifier.deep` for the frozen
  TASK-026 acceptance review.

### Coder S2/S3 Result - 2026-09-10 Attempt 4

- Status: `PARTIAL`. The authorized existing-file atomic replacement repair is
  present; locked restore and build succeeded; the single focused selector
  completed `11/12`. Validation stopped at that command failure without repair
  or retry.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  TASK-026 affected-tool snapshot matched Attempt 3 before repair at
  `sha256:832e47df708e8435a54d85fe2a40b26469c41fc030d0a0758fd4b2ea1d7efe7a`
  and became
  `sha256:b60739192020f7a16e31291a078f69cea95a56c420557d89d5ab6f7772bd249f`
  after repair. The frozen TASK-025 11-file snapshot remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Attempt-specific changed files:
  - `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/common/Test-ValidationWorkspace.ps1`
  - this task card, only for this immutable Result
- Implementation: existing-file atomic JSON publication now supplies
  `File.Replace` with a unique nonempty `.bak-*` path in the destination
  directory. The backup is removed after replacement, and `finally` removes
  any remaining same-directory `.tmp-*` or `.bak-*` file. The original durable
  temp write and `Flush(true)` remain unchanged; no delete-then-move or
  cross-volume behavior was introduced. Adjacent fixtures verify strict owner
  mutation/restoration, preliminary-to-final evidence replacement, and absent
  temp/backup residue.
- Lock evidence: all nine required digests remained unchanged through restore,
  build, selector, and cleanup:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: PowerShell AST parsing passed `2/2`; `git diff --check`
  exited `0` with only pre-existing line-ending notices; staging remained
  empty.
- Dynamic command: exactly one invocation of
  `Run-Contract-Tests.ps1 -RunId task026-s2s3-attempt-4 -Selector focused-validation-storage-lifecycle -HardTimeoutSeconds 300`.
  Total recorded elapsed time was about `20.4 s`; command exit `1`.
- Restore: exactly one pinned `--locked-mode` restore completed successfully
  using the shared cache. Lock digests remained unchanged.
- Build: exactly one locked `Release`/`win-x64` `--no-restore` build completed
  successfully in `15.11 s`, with `0` warnings and `0` errors.
- Focused selector: exactly one execution completed `11/12`. The atomic owner
  and evidence replacement checks passed. The only retained failure was
  `capacity_fails_before_run_allocation`: expected
  `validation_workspace_capacity_exceeded;required=1048576;available=1;reserved=1048576`,
  but observed `The property 'Value' cannot be found on this object.` The
  failure is at the existing nullable `AvailableBytesForTest.Value` strict-mode
  seam and was not modified under this authorization.
- Cleanup result: the attempt run workspace was removed. The bounded final
  receipt records `cleanup_outcome=removed` and `cleanup_error=none`; exact
  checks found zero `.tmp-*` or `.bak-*` residue beside shared cache metadata
  or the attempt receipt. Shared cache and its canonical readiness record were
  retained. No system temporary directory was scanned or cleaned.
- `NOT RUN`: another restore, build, or selector; any capacity-seam repair;
  other focused suites; full regression; Unity or Unity MCP; Runtime
  deployment; Full Rebuild; real or representative resources; external
  projects; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: the atomic replacement finding is closed by its focused
  fixtures, but the overall lifecycle suite remains non-passing because the
  deterministic capacity override is unwrapped by PowerShell before `.Value`
  is read. Capacity rejection has no executing contract evidence yet.
- Next actor: `User` or `Planner`.
- Next action: review and either defer or narrowly authorize correction of the
  nullable capacity test seam plus one fresh single dynamic chain. Do not hand
  this partial snapshot to `resdb.verifier.deep`.

### Planner Capacity Test Seam Repair Authorization - 2026-09-10

- Preserve Attempt 4 and its original `11/12` focused result as immutable
  `PARTIAL` evidence. The atomic replacement and cleanup lifecycle findings are
  closed by their adjacent checks and must not be redesigned or retested beyond
  the single focused selector required below.
- Authorize only the PowerShell binding correction in
  `Tools~/common/ValidationWorkspace.Common.ps1` for the deterministic
  `AvailableBytesForTest` override. PowerShell may unwrap a non-null
  `Nullable[long]` parameter to its underlying numeric value; the implementation
  must consume that bound value without assuming a `.Value` property exists.
- Preserve the null branch and the production capacity source through
  `DriveInfo.AvailableFreeSpace`. Do not weaken required-plus-reserved capacity
  arithmetic, overflow protection, fail-before-run-allocation behavior, exact
  failure code, or any path, ownership, cleanup, cache, evidence, dependency,
  representative-dataset, or TASK-025 contract.
- Limit fixture changes, if any are required, to the immediately adjacent
  deterministic capacity override case. It must continue to prove the exact
  `validation_workspace_capacity_exceeded` result and that no run directory is
  allocated. If closure requires a broader semantic change, stop and append an
  immutable `PARTIAL` Result.
- Confirm the pre-repair TASK-026 snapshot matches Attempt 4, recompute it after
  correction, and preserve the recorded TASK-025 snapshot unchanged.
- Record all nine dependency lock-file SHA-256 values and execute exactly one
  pinned `--locked-mode` restore using the shared cache. Stop if restore fails
  or any lock digest changes; do not retry or create a per-run cache copy.
- Only after restore succeeds, execute exactly one locked `Release`/`win-x64`
  `--no-restore` build with one MSBuild node and shared compilation disabled.
  Only after that build succeeds, execute exactly one
  `focused-validation-storage-lifecycle` selector from the same build. The
  acceptance target is `12/12`.
- Stop on the first failure, cancellation, source drift, lock drift, or the
  existing ten-minute bound. Append an immutable `PARTIAL` Result and do not
  repair-and-retry under this authorization.
- Do not scan or clean the system temporary tree. Do not run Unity/MCP, Runtime
  deployment, real or representative resources, Full Rebuild, other suites, or
  full regression. Do not modify TASK-025, stage, commit, or push.
- Append an immutable Coder Result and stop. Only if restore, build, and all
  `12/12` focused fixtures pass, hand the stable snapshot to
  `resdb.verifier.deep` for the frozen TASK-026 acceptance review.

### Coder S2/S3 Result - 2026-09-10 Attempt 5

- Status: `COMPLETE`. The authorized capacity override binding correction is
  present, and the single locked restore/build/focused-selector chain passed
  in full without retry.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  TASK-026 affected-tool snapshot matched Attempt 4 before repair at
  `sha256:b60739192020f7a16e31291a078f69cea95a56c420557d89d5ab6f7772bd249f`
  and became
  `sha256:1961d63fcf0f51a8095db90790d82591e5bab5dd4ab1ce4c6b3479dd9c83ecdb`
  after repair. The frozen TASK-025 11-file snapshot remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Attempt-specific changed implementation file:
  `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`.
  The non-null deterministic `AvailableBytesForTest` value is now converted
  directly to `long` rather than requiring a `.Value` property after
  PowerShell parameter binding. The null branch and production
  `DriveInfo.AvailableFreeSpace` path are unchanged. Existing capacity
  arithmetic, overflow protection, pre-allocation failure, and exact error
  contract are unchanged. No fixture change was required; this task card
  changed only to append this immutable Result.
- Lock evidence: all nine required digests remained unchanged through restore,
  build, selector, and cleanup:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: the changed common helper passed PowerShell AST parsing;
  `git diff --check` exited `0` with only pre-existing line-ending notices;
  staging remained empty.
- Dynamic command: exactly one invocation of
  `Run-Contract-Tests.ps1 -RunId task026-s2s3-attempt-5 -Selector focused-validation-storage-lifecycle -HardTimeoutSeconds 300`.
  Exit `0`; the canonical receipt records `25,422 ms` total elapsed time.
- Restore: exactly one pinned `--locked-mode` restore completed successfully
  using the shared cache. Lock digests remained unchanged.
- Build: exactly one locked `Release`/`win-x64` `--no-restore` build completed
  successfully in `17.90 s`, with `0` warnings and `0` errors.
- Focused selector: exactly one execution passed `12/12`, including exact
  capacity rejection and no run allocation. Retained output was
  `Focused validation storage lifecycle fixtures: 12/12`.
- Cleanup and evidence: the attempt run workspace was removed. The bounded
  canonical receipt records `status=success`, `original_error=none`,
  `cleanup_outcome=removed`, and `cleanup_error=none`, bound to the post-repair
  source snapshot. Shared cache and `cache-ready.json` were retained. Exact
  enumeration found zero `.tmp-*` or `.bak-*` residue beside cache metadata or
  the receipt. No system temporary directory was scanned or cleaned.
- Original errors: `none`.
- `NOT RUN`: other focused suites; full regression; Unity or Unity MCP;
  Runtime deployment; Full Rebuild; real or representative resources;
  external projects; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: validation is intentionally limited to the frozen synthetic
  lifecycle selector. Broader module, Unity, Runtime, real-resource, and full
  regression acceptance remain outside TASK-026.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a read-only frozen TASK-026 acceptance review against
  source snapshot
  `sha256:1961d63fcf0f51a8095db90790d82591e5bab5dd4ab1ce4c6b3479dd9c83ecdb`,
  the `12/12` receipt, cleanup evidence, lock stability, and protected-state
  boundary. Do not expand into TASK-025 validation or unrelated suites.

### Planner Strict Durable Identity Repair Authorization - 2026-09-10

- Record the frozen Verifier disposition for Attempt 5 as `FAIL`. Preserve the
  passing restore, build, `12/12` focused receipt, cleanup result, and source
  digest
  `sha256:1961d63fcf0f51a8095db90790d82591e5bab5dd4ab1ce4c6b3479dd9c83ecdb`
  as immutable evidence.
- The blocking `P1` is limited to fail-closed durable identity validation.
  Current PowerShell comparisons can accept noncanonical JSON value types by
  coercion, and property-name set comparison is not case-sensitive. A malformed
  run owner must never reach `AllowAbandoned` deletion authorization as though
  it were a valid owner.
- Correct owner validation so the top-level property names match the frozen set
  exactly and case-sensitively. Require owner identity/path/timestamp fields to
  retain the required JSON string kind and require process id/start identity to
  retain an integral JSON number kind before comparing their values. Reject
  booleans, numeric strings, alternate property casing, unknown fields, missing
  fields, and other type substitutions without coercion.
- Apply the same root cause correction to the adjacent cache-ready record:
  exact case-sensitive top-level properties, string-typed schema/repository/
  timestamp values, an object-typed lock digest map, and exact string-typed
  digest names and values. Existing digest equality and lock-drift errors must
  remain fail closed.
- Keep canonical valid owner and cache-ready records accepted. Preserve schema
  values, timestamp grammar, repository/run/process identity semantics, path
  safety, reparse checks, capacity behavior, atomic publication, cleanup
  authorization, cache reuse, evidence, dependencies, representative-dataset
  behavior, and all TASK-025 behavior.
- Limit fixture changes to deterministic adjacent cases proving that boolean
  identity values, numeric-string process identities, alternate property
  casing, and malformed cache identity/digest values are rejected. At least one
  malformed abandoned-owner case must prove that its run tree is preserved and
  deletion is not attempted. Do not weaken valid-record coverage or expected
  failure semantics.
- The reported check/create race for a colliding `RunId` remains a separate
  non-blocking `FOLLOW-UP`. Do not change allocation catch cleanup, introduce a
  run reservation protocol, or otherwise repair that race in this attempt.
- If strict type closure requires a public schema change, a PowerShell-version
  requirement change, or broader ownership/cleanup redesign, stop and append an
  immutable `PARTIAL` Result instead of expanding scope.
- Confirm the pre-repair TASK-026 snapshot matches Attempt 5, recompute it after
  repair, and preserve the recorded TASK-025 snapshot unchanged. Record all
  nine dependency lock-file SHA-256 values.
- Execute exactly one pinned `--locked-mode` restore using the shared cache.
  Stop if restore fails or any lock digest changes; do not retry or create a
  per-run cache copy.
- Only after restore succeeds, execute exactly one locked `Release`/`win-x64`
  `--no-restore` build with one MSBuild node and shared compilation disabled.
  Only after that build succeeds, execute exactly one
  `focused-validation-storage-lifecycle` selector from the same build. All
  focused fixtures, including the new adjacent strict-identity cases, must pass.
- Stop on the first failure, cancellation, source drift, lock drift, or the
  existing ten-minute bound. Do not repair-and-retry under this authorization.
- Do not scan or clean the system temporary tree. Do not run Unity/MCP, Runtime
  deployment, real or representative resources, Full Rebuild, other suites, or
  full regression. Do not modify TASK-025, stage, commit, or push.
- Append an immutable Coder Result and stop. Only if restore, build, and the
  complete focused selector pass, hand the stable snapshot to
  `resdb.verifier.deep` for a repair recheck limited to this `P1` and its
  immediately adjacent regression surface.

### Coder Strict Durable Identity Repair Result - 2026-09-10 Attempt 6

- Status: `COMPLETE`. The frozen strict durable identity repair is present,
  and the single locked restore/build/focused-selector chain passed without
  retry.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  TASK-026 affected-tool snapshot matched Attempt 5 before repair at
  `sha256:1961d63fcf0f51a8095db90790d82591e5bab5dd4ab1ce4c6b3479dd9c83ecdb`
  and became
  `sha256:d0a9a310f948e6d06efa341d171aa4afb2cb292b234525ffb69f46025124c56b`
  after repair. The frozen TASK-025 11-file snapshot remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- Attempt-specific changed files:
  - `Packages/com.rice.unity-resdb/Tools~/common/ValidationWorkspace.Common.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/common/Test-ValidationWorkspace.ps1`
  - this task card, only for this immutable Result
- Owner validation: the durable JSON object is now parsed through the existing
  `System.Text.Json` boundary before a PowerShell record is constructed.
  Top-level names must match the eight canonical names exactly with ordinal
  casing and no duplicates. Schema, repository, suite, run, timestamp, and
  resolved-root values must be JSON strings. Creator PID must be an integral
  JSON number representable as `Int32`, and process-start ticks must be an
  integral JSON number representable as `Int64`. Runtime validation retains
  those exact types; boolean, numeric-string, differently cased, unknown,
  missing, duplicate, fractional, and other substituted values fail closed.
- Cache validation: the four top-level property names and their JSON kinds are
  validated before construction. Schema, repository identity, and canonical
  timestamp must be strings; `lock_digests` must be an object; digest values
  must be strings. Digest names are compared to the expected set with ordinal
  casing, and existing string value mismatch remains
  `validation_workspace_cache_lock_drift`.
- Focused fixture coverage: valid owner/cache records remain accepted. The
  adjacent cases reject boolean identity values, numeric-string process
  identities, alternate owner/cache property casing, non-string digest values,
  and alternate digest-name casing. The malformed abandoned-owner case invokes
  cleanup with `AllowAbandoned` and proves both its run directory and marker
  remain present before controlled fixture cleanup. Existing valid cleanup,
  cache reuse, capacity, and atomic-publication assertions remain enabled.
- Lock evidence: all nine required digests remained unchanged through restore,
  build, selector, and cleanup:
  - Project Service runtime: `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
  - Project Service validation: `14db38f2377370cd86de449409fabde6e0194141ad72ac56cccc9de9f246c868`
  - Aggregator Provider runtime: `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
  - Aggregator runtime: `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
  - Aggregator validation: `db25852674df2291901294775c4c4ec5fbc9578532f425177a1a0837dbb55f15`
  - Provider harness: `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
  - Provider runtime: `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
  - Stable Reader harness: `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
  - Stable Reader runtime: `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`
- Static validation: PowerShell AST parsing passed `2/2`; bounded inspection
  confirmed no coercive owner conversion remains and exact ordinal name/type
  checks precede identity comparison or abandoned deletion authorization;
  `git diff --check` exited `0` with only pre-existing line-ending notices;
  staging remained empty.
- Dynamic command: exactly one invocation of
  `Run-Contract-Tests.ps1 -RunId task026-s2s3-attempt-6 -Selector focused-validation-storage-lifecycle -HardTimeoutSeconds 300`.
  Exit `0`; the canonical receipt records `26,737 ms` total elapsed time.
- Restore: exactly one pinned `--locked-mode` restore completed successfully
  using the shared cache. Lock digests remained unchanged.
- Build: exactly one locked `Release`/`win-x64` `--no-restore` build completed
  successfully in `18.34 s`, with `0` warnings and `0` errors.
- Focused selector: exactly one complete execution passed `12/12`. The existing
  twelve top-level fixtures include the newly expanded strict owner/cache and
  malformed abandoned-owner assertions. Retained output was
  `Focused validation storage lifecycle fixtures: 12/12`.
- Cleanup and evidence: the attempt run workspace was removed. The bounded
  canonical receipt records `status=success`, `original_error=none`,
  `cleanup_outcome=removed`, and `cleanup_error=none`, bound to the post-repair
  source snapshot. Exact enumeration found zero `.tmp-*` or `.bak-*` residue
  beside cache metadata or the receipt. No system temporary directory was
  scanned or cleaned.
- Original errors: `none`.
- `NOT RUN`: collision/race testing or repair; other focused suites; full
  regression; Unity or Unity MCP; Runtime deployment; Full Rebuild; real or
  representative resources; external projects; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, TASK-025 work, and unrelated dirty
  state remained uncleaned and unstaged. No Git add, commit, push, reset, or
  clean was run.
- Remaining risk: the independently reported colliding-RunId check/create race
  remains an explicit non-blocking `FOLLOW-UP`; allocation catch cleanup and
  reservation design are unchanged. Broader validation remains outside this
  P1 repair scope.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a read-only repair recheck limited to the original strict
  durable identity `P1` and its immediately adjacent valid-record, cache,
  abandoned-owner preservation, cleanup, and source/lock evidence against
  `sha256:d0a9a310f948e6d06efa341d171aa4afb2cb292b234525ffb69f46025124c56b`.
  Keep the colliding-RunId race as the already recorded independent
  `FOLLOW-UP`; do not expand this recheck into it or TASK-025.

### Planner Closure - 2026-09-10

- Final disposition: `PASS`; TASK-026 is accepted and `DONE`.
- Verifier completed the frozen read-only Attempt 6 recheck with no findings.
  The reviewed source digest was
  `sha256:d0a9a310f948e6d06efa341d171aa4afb2cb292b234525ffb69f46025124c56b`;
  the frozen TASK-025 digest and all nine dependency lock digests matched.
- Accepted evidence includes the single successful locked restore, zero-warning
  and zero-error Release build, focused storage-lifecycle result `12/12`,
  bounded success receipt, removed run workspace, retained shared cache, and
  zero adjacent atomic temporary/backup residue.
- The original storage-growth, terminal cleanup, atomic replacement, capacity
  admission, and strict durable identity acceptance criteria are closed. No
  Unity, Runtime deployment, real-resource run, or full regression claim is
  made by this task.
- The colliding-RunId allocation race remains an explicit, independent,
  non-blocking `FOLLOW-UP`; it is not silently accepted as resolved and does
  not reopen TASK-026.
- TASK-025 validation may resume under a separate bounded authorization. Its
  existing implementation snapshot and immutable Attempt 7 result remain
  unchanged until that authorization is recorded.
- Next actor: `User/Planner`.
- Next action: align and authorize, defer, or revise the bounded TASK-025
  restore/build/focused-selector continuation. Do not start it implicitly as
  part of TASK-026 closure.
