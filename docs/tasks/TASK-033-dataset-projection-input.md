# TASK-033: Close the sanitized Dataset projection input

## Status

DOING

- Parent task: `TASK-032`
- Depends on: `TASK-020`, `TASK-021`, `TASK-030`, `TASK-031`, `TASK-032`
- Roadmap capability: `Rebuild Projection Gate`, sanitized Dataset input slice
- Active actor: `User/Planner` (Stage A PASS; Stage B decision required)
- Active writer: `none`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task joins a private immutable Dataset, strict Manifest
  and receipt identity, source-free aggregation, size-aware projection, and a
  release decision boundary. Incorrect binding could authorize an expensive
  representative run using unrelated or incomplete evidence.

## Objective

Close the real-input side of the Rebuild Projection Gate without capturing or
reopening project sources. Convert one already published, immutable
Representative Dataset into a bounded, source-free projection input; bind that
input to its Dataset evidence and the current code/configuration snapshot; and
feed it through the existing projection runner.

This task has two stages. Stage A implements and validates the input adapter
using bounded fixtures. Stage B may read the existing private Dataset exactly
once only after a separate User authorization. Creating or dispatching this
card does not authorize Stage B.

## Scope

- Extend the existing Rebuild Projection input/runner/report boundary so it can
  consume an explicit `sanitized_aggregate`; do not leave production execution
  hard-wired to `CreateSyntheticCalibrationInput()`.
- Reuse the existing Representative Dataset Manifest, capture receipt, strict
  JSONL reader, record-state validation, Provider classification, and digest
  verification. Share or extract a narrow adapter instead of implementing a
  second permissive Dataset parser.
- Produce bounded route/size buckets for `identity_only`, `ordinary_yaml`, and
  `large_yaml_v4`, plus total and coverage counters needed to prove that every
  eligible indexed record was classified exactly once.
- Bind the canonical sanitized input and report to the Dataset Manifest digest,
  locked records digest, projection source snapshot, effective profile/config
  digest, bucket policy identity, assumptions, and exact calibration evidence.
- Add one focused selector for the Dataset-input boundary and retain the direct
  existing Rebuild Projection Gate regression when shared runner behavior
  changes.
- Update the directly affected contract documentation only when the durable
  input/report shape or decision semantics change.

## Frozen Stages

### Stage A: implementation and bounded fixtures

- Use generated, positively owned fixture Dataset evidence only. Exercise the
  same strict reader and adapter that Stage B would use.
- Prove valid input, Manifest/records/receipt mismatch, duplicate or
  noncanonical record order, incomplete coverage, unsupported classification,
  invalid record state, cancellation, output ownership, and cleanup behavior.
- Preserve `synthetic_calibration` as a valid diagnostic input that always
  returns `INCONCLUSIVE` for real-run eligibility.

### Stage B: private Dataset projection

- Stage B is a separate User gate. Before it starts, report the exact logical
  Dataset identity, files that will be read, output class, estimated duration,
  hard bound, and stop conditions without printing a private physical path.
- After explicit User authorization, stream the already published Manifest and
  records JSONL once. Do not enumerate or open `Assets`, Packages, source files,
  or `.meta` files. Do not create a replacement Dataset.
- Persist only a source-free aggregate/report below a positively owned private
  report root. Never copy raw records, logical paths, GUIDs, content hashes, or
  private Dataset files into tracked files, task text, console output, or
  validation evidence.
- Stop after the projection disposition. A result in any band does not start or
  authorize a Full Rebuild.

## Constraints

- `sanitized_aggregate` qualifies for a real projection only when the capture
  receipt, Dataset Manifest, records byte length/digest, canonical record
  stream, aggregate totals, Provider mapping, bucket policy, source snapshot,
  and profile/configuration bindings are all complete and mutually consistent.
- Missing input, stale or mismatched identity, unsupported record coverage,
  invalid evidence, cancellation, ownership failure, or incomplete cleanup must
  return `BLOCKED` or `INCONCLUSIVE`; it must not silently drop records, reuse a
  synthetic count, or produce an eligible projection.
- Size buckets are decision inputs, not decorative report fields. The model
  must consume a deterministic documented size policy and source-free
  calibration evidence. If a bucket lacks applicable calibration, the decision
  remains `INCONCLUSIVE`; do not apply an unqualified per-record route average.
- Keep the existing `600s` / `750s` decision bands and uncertainty semantics.
  Do not reduce the correctness, capacity, route, publication, Evidence,
  cleanup, or fail-closed gates established by TASK-032.
- Do not change the production Fast Worker routes, large-YAML v4 algorithm,
  parser count/profile, Source Epoch, Governor, publication, SQLite schema, or
  user settings in this task.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Coder and Verifier must not launch Unity, create a Unity project, or start a
  background Unity validation process. If Unity MCP is unavailable, notify the
  User rather than reconnecting or reconfiguring it; Unity MCP is not required
  for Stage A.
- Do not stage, commit, push, or clean protected/unrelated local state. Stop on
  the first validation failure and preserve one immutable attempt result; no
  automatic retry.

## Non-goals

- No second Representative Dataset capture or source inventory.
- No source/`.meta` content read, AssetDatabase access, Unity, Runtime
  deployment, Project Service index command, Full Rebuild, or Forensic Capture.
- No performance tuning or architecture rewrite before a trustworthy projection
  identifies the applicable decision band and largest modeled cost.
- No user-facing extension policy, suffix editor, advanced UI, release-wide
  regression, or package publication.

## Acceptance Criteria

- [ ] The runner accepts an explicit validated `RebuildProjectionInput`; the
  synthetic path remains explicit and cannot qualify a real run.
- [ ] One strict Dataset adapter reuses the existing Manifest/receipt/JSONL
  validation boundary and proves exact byte/digest, order, uniqueness, state,
  Provider totals, and aggregate reconciliation without reopening sources.
- [ ] Every eligible indexed record contributes exactly once to a documented
  route and size bucket; excluded/non-indexable records remain separately
  reconciled and are never guessed into a production route.
- [ ] The sanitized input has a deterministic canonical digest and contains no
  logical path, physical path, GUID, source/meta digest, raw record, or private
  machine identity.
- [ ] The projection report binds Dataset, source, profile/configuration,
  policy, assumptions, calibration cells, coverage, formula, uncertainty, and
  cleanup strongly enough to reproduce the decision from the report alone.
- [ ] Size-aware projection either has applicable calibration for every bucket
  or returns `INCONCLUSIVE`; missing coverage cannot yield
  `eligible_for_user_authorization`.
- [ ] Stage A valid and fail-closed fixtures pass under one bounded focused
  selector, and the existing TASK-032 focused regression passes if shared
  runner behavior changed.
- [ ] Stage B remains `NOT AUTHORIZED` until a separate User decision. If later
  authorized, it performs one bounded private Dataset stream and emits only the
  sanitized report and its disposition.

## Verification

- Primary selector:
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`
- Toolchain: at most one pinned locked restore when required, then one serial
  `Release`/`win-x64` `--no-restore` build with zero warnings/errors.
- Adjacent selector: one `focused-rebuild-projection-gate` run only when shared
  runner/input/report behavior changes.
- Total Stage A validation budget: `<=600s`; stop at the first build, selector,
  evidence, timeout, ownership, or cleanup failure. Do not retry.
- Stage B command, input identity, output identity, duration bound, and evidence
  review are defined only after User authorization; Stage A must not infer or
  execute them.
- Full regression, Unity/MCP, Runtime deployment, real Full Rebuild, and other
  suites are `NOT RUN`.

## Result

Coder and Verifier append concise immutable results containing changed files,
source/Dataset/config bindings, exact fixture and bucket counts, decision and
reason, original error, cleanup outcome, and remaining risk. Results must not
contain private paths, logical resource paths, GUIDs, content hashes, process
identities, or raw Dataset records.

## Next

- Actor: User/Planner
- Action: review this frozen task card and explicitly dispatch Stage A. Stage B
  remains behind a separate User authorization after Stage A passes.

### Planner Dispatch - Stage A - 2026-09-16

- Decision: `AUTHORIZED` and dispatched to `resdb.coder.deep`.
- Execute Stage A only: implement the strict, source-free Dataset adapter and
  projection-input boundary using owned generated fixtures; add the focused
  selector and the directly affected TASK-032 regression if shared behavior
  changes.
- Do not read the existing private Dataset yet. Do not enumerate or open
  `Assets`, Packages, source files, or `.meta` files; do not start Unity/MCP,
  Runtime deployment, Project Service indexing, Full Rebuild, or Forensic
  Capture. Stage B remains a separate User gate.
- Use at most one locked restore, one serial Release/win-x64 `--no-restore`
  build, and one focused selector chain within `600s`; stop at the first
  failure, do not retry, and append an immutable Coder Result. Do not stage,
  commit, push, or clean unrelated/protected state.
- Hand off to `resdb.verifier.deep` only after the build and focused selector
  are complete with a stable source snapshot. Otherwise return the bounded
  partial result to User/Planner.

### Coder Result - Stage A Attempt 1 - 2026-09-16

- Status: `PARTIAL`.
- Source identity:
  - branch: `codex/resdb-development`
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
  - validation source snapshot SHA-256:
    `4bc36c79457dc4c4d0831346c59d432dff872aa6c348ae1a4bcfa60d1e93392e`
  - the source snapshot and all nine pinned lock-file digests were identical
    before and after the single validation chain.
- Implemented snapshot:
  - added a strict canonical Dataset-to-projection adapter and durable
    `resdb-rebuild-projection-input-v1` codec;
  - shared the existing Manifest, terminal capture receipt, canonical JSONL,
    record-state, Provider aggregate, and byte/digest validation path with
    Representative Project Entry composition;
  - added exact coverage, route/size buckets, receipt/Manifest/records/scope,
    source snapshot, settings/effective-profile, policy, and Provider bindings;
  - changed projection calibration matching to exact route plus size bucket and
    recorded calibration source-byte evidence;
  - made the runner accept an explicit validated input while preserving
    `synthetic_calibration` as non-qualifying;
  - added the focused selector, six generated Stage A fixtures, the three-item
    TASK-032 adjacent regression, and the directly affected contract document.
- Changed implementation and contract files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryComposer.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionDatasetAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`
  - `docs/contracts/rebuild-projection-gate-v1.md`
  - `docs/contracts/README.md`
- Focused validation:
  - PowerShell AST parse: `PASS`.
  - `git diff --check`: `PASS`.
  - one pinned locked restore: `PASS`, exit `0`.
  - one serial `Release`/`win-x64` `--no-restore` build: `PASS`, exit `0`,
    warnings/errors `0/0`.
  - one `focused-rebuild-projection-input` selector: `FAIL`, exit `1`.
  - Stage A fixtures: `0/6`; each stopped before adapter behavior because the
    generated Dataset capture used the Project Service report root rather than
    the stricter Representative Project Entry report root.
  - adjacent TASK-032 regression: `3/3 PASS` in the same selector process.
  - canonical validation evidence status: `failure`; elapsed `41467 ms`;
    cleanup outcome `removed`; cleanup error `none`; owned run directory absent.
- Original error:
  - code: `representative_entry_path_outside_report_root`
  - message: `Representative entry temporary output escaped its report root.`
  - first observed at generated receipt construction through
    `RepresentativeDatasetPaths`; no private Dataset was opened.
- Attempt boundary:
  - the selector internally evaluated its registered fixtures before returning
    the aggregate failure; no second selector, restore, or build was started;
  - no source fix or validation retry was attempted after this first command
    failed;
  - no staging, commit, push, Unity/MCP, Runtime deployment, indexing,
    Full Rebuild, Forensic Capture, real resource access, or other suite ran.
- Remaining risk:
  - the code compiles, but all new Stage A behavioral assertions remain
    unproven until the owned generated capture root is aligned with the existing
    Representative Dataset ownership contract and a separately authorized
    attempt passes;
  - the explicit input and projection semantics must not be treated as accepted
    based on the passing build or TASK-032 regression alone.
- Next actor: `User/Planner`.
- Next action: review this immutable partial result and, if desired, authorize
  one narrow fixture-root repair plus a new bounded validation attempt.

### Planner Authorization - Stage A Attempt 2 - 2026-09-16

- Decision: `AUTHORIZED` as one continuous corrective attempt inside
  TASK-033. Attempt 1 remains immutable `PARTIAL` evidence; its build and
  adjacent TASK-032 result must not be relabelled as Stage A acceptance.
- Correct only the generated Stage A fixture capture/output root so it is
  contained by the existing `RepresentativeDatasetPaths` representative
  project-entry report root. Preserve the existing ownership contract and use
  one positively owned temporary capture per fixture. Do not change the
  production Dataset adapter, Manifest/receipt schema, route classification,
  size-aware projection semantics, or fail-closed behavior.
- Run one fresh bounded chain: at most one pinned locked restore if needed, one
  serial `Release`/`win-x64 --no-restore` build, and exactly one
  `focused-rebuild-projection-input` selector. Run the TASK-032 adjacent
  regression only as the selector's already-defined direct check; do not add
  suites. Total wall budget is `<=600s`; stop at the first build, selector,
  evidence, ownership, timeout, or cleanup failure, with no retry or reused
  run ID.
- Keep all six Stage A fixtures and their strict assertions. A passing build or
  adjacent regression alone is insufficient; the six input-boundary fixtures
  must execute and report their exact counts and cleanup. Stage B private
  Dataset reading remains unauthorized.
- No Unity/MCP, Runtime deployment, source/`.meta` reads, Assets or Packages
  enumeration, Project Service indexing, Full Rebuild, Forensic Capture, full
  regression, AIServer Memory/Wiki query, staging, commit, push, or cleanup of
  unrelated/protected state.
- Next actor: Coder (`resdb.coder.deep`). Next action: apply only the fixture
  root correction, run the one bounded chain, append an immutable Attempt 2
  Coder Result including the original error, six-fixture count, adjacent check,
  source binding, and cleanup outcome. Hand off to Verifier only if the build
  and focused selector complete successfully; otherwise stop and return the
  partial result to User/Planner.

### Coder Result - Stage A Attempt 2 - 2026-09-16

- Status: `PARTIAL`.
- Attempt identity:
  - branch: `codex/resdb-development`
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
  - validation run id: `20260916T050323264Z`
  - validation source snapshot SHA-256:
    `2addf63be866db48fa2d202cef414c36a2f5972a2a2b863d8859b94ca16bf97c`
- Scope change:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`
    only; generated fixture capture/output ownership was moved to the
    representative project-entry report root, with matching fixture cleanup
    ownership checks. No production adapter, schema, routing, projection, or
    fail-closed behavior was changed.
- Bounded validation (first failure stopped the attempt):
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `FAIL`, exit `1`;
  - build diagnostics: one `CS0103` error, zero warnings;
  - `focused-rebuild-projection-input`: `NOT RUN` because the build failed;
  - the registered TASK-032 adjacent check: `NOT RUN`;
  - elapsed time: `20040 ms`.
- Original error:
  - `RebuildProjectionInputContractTests.cs(791,17)` reports `CS0103` because
    `PublishReceipt` still references the removed fixture-local `paths` value.
    This is a test-fixture compile error introduced while aligning the new
    ownership object; it does not establish or disprove any Dataset adapter
    behavior.
- Cleanup and evidence:
  - canonical validation evidence status: `failure`;
  - owned validation run cleanup: `removed`;
  - cleanup error: `none`;
  - no retry, second selector, staging, commit, push, Unity/MCP, Runtime
    deployment, private Dataset access, source/`.meta` access, indexing, Full
    Rebuild, Forensic Capture, or other suite was performed;
  - the six Stage A fixtures and TASK-032 adjacent assertions remain
    unverified in this attempt.
- Protected and unrelated state: preserved; no protected local state was
  staged, cleaned, or modified.
- Next actor: `User/Planner`.
- Next action: review this immutable partial result and, only if desired,
  authorize a separate bounded attempt to correct the remaining fixture-local
  reference before rerunning the single restore/build/selector chain. Do not
  treat Attempt 1 or this build as Stage A acceptance.

### Planner Authorization - Stage A Attempt 3 - 2026-09-16

- Decision: `AUTHORIZED` as a new bounded corrective attempt inside TASK-033.
  Attempts 1 and 2 remain immutable `PARTIAL` evidence. Pre-dispatch identity
  was rechecked: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, and the existing
  protected local state remained unmodified and unstaged.
- The only authorized source file is
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`.
  Preserve Attempt 2's generated capture/output root and representative
  project-entry ownership/cleanup boundary. In `OwnedDatasetFixture.PublishReceipt`,
  replace the remaining fixture-local `paths` reference that causes `CS0103`
  with the already validated `RepresentativeProjectEntryPaths` or project-root
  local value. Make no other semantic change.
- Do not change production Dataset adapter code, Manifest/receipt schema,
  route classification, size-aware projection, validation, fail-closed
  behavior, the six Stage A fixtures, the TASK-032 adjacent check, or any
  assertion meaning. Do not overwrite the prior attempt reports.
- Before validation, recompute the complete TASK-033 source snapshot identity.
  Then run at most one pinned locked restore, exactly one serial
  `Release`/`win-x64 --no-restore` build, and, only if the build succeeds,
  exactly one `Run-Contract-Tests.ps1 -Selector
  focused-rebuild-projection-input -HardTimeoutSeconds 600` invocation. The
  selector must execute all six Stage A fixtures and retain the three TASK-032
  adjacent checks.
- Total attempt budget is `<=600s`. Stop immediately at the first build,
  selector, ownership, evidence, cleanup, source-drift, or timeout failure; do
  not retry or automatically begin Attempt 4. No private Dataset read; no
  Assets, Packages, source, or `.meta` enumeration/read; no Unity/MCP, Runtime,
  Index, Full Rebuild, Forensic Capture, real resources, other suite, full
  regression, AIServer Memory/Wiki query, staging, commit, push, or protected
  state cleanup/change.
- Append one immutable Attempt 3 Coder Result containing attempt/run ID,
  branch, HEAD, source snapshot digest, exact changed file, command/exit-code
  evidence, six-fixture and three-adjacent counts, original error if any,
  cleanup/evidence outcome, NOT RUN scope, remaining risk, and `next_handoff`
  with owner/action/gate/dispatch_status.
- Next actor: Coder (`resdb.coder.deep`). Next action: execute this Attempt 3
  exactly once. Hand the stable snapshot to `resdb.verifier.deep` only if the
  build and focused selector pass completely; otherwise return the bounded
  `PARTIAL` result to User/Planner.
- Dispatch status: `pending_manual_relay`; the Planner recorded the complete
  authorization, but the Codex cross-session messaging transport was
  unavailable. No Coder execution is claimed until the User relays the start
  instruction or the destination session reports receipt.

### Coder Result - Stage A Attempt 3 - 2026-09-16

- Status: `PARTIAL`.
- Attempt identity:
  - branch: `codex/resdb-development`
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
  - validation run id: `20260916T051431624Z`
  - validation source snapshot SHA-256:
    `d97d7c94c03d3f5229781f827d55603b106cf65184a62b9f1b9ab81edf758b0c`
- Scope change:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`
    only; the remaining fixture-local project-root reference was replaced with
    the already validated representative-entry project root. No production
    adapter, schema, route, projection, or fail-closed behavior changed.
- Bounded validation (first selector failure stopped the attempt):
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `PASS`, exit `0`,
    warnings/errors `0/0`;
  - one `focused-rebuild-projection-input` selector: `FAIL`, exit `1`;
  - Stage A fixtures: `4/6`;
  - registered TASK-032 adjacent check: `3/3 PASS`;
  - elapsed time: `34620 ms`.
- Original selector errors:
  - `owned_dataset_produces_bound_source_free_input_and_explicit_report`:
    `The valid Dataset did not reconcile exact coverage, Provider, route, and
    size buckets.`
  - `missing_bucket_calibration_and_synthetic_input_are_inconclusive`:
    `Projection input buckets are invalid or duplicated.`
  - Both failures occurred in the existing Stage A assertions after the root
    correction; they were not masked or weakened.
- Cleanup and evidence:
  - canonical validation evidence status: `failure`;
  - owned validation run cleanup: `removed`;
  - cleanup error: `none`;
  - no retry, second selector, staging, commit, push, Unity/MCP, Runtime
    deployment, private Dataset access, source/`.meta` access, indexing, Full
    Rebuild, Forensic Capture, or other suite was performed.
- Protected and unrelated state: preserved; no protected local state was
  staged, cleaned, or modified.
- Next actor: `User/Planner`.
- Next action: review this immutable partial result and decide whether to
  authorize a separate narrow fixture/contract repair. The build and adjacent
  regression passing alone do not establish Stage A acceptance, and this
  attempt must not be handed to `resdb.verifier.deep` as a stable pass.

### Planner Authorization - Stage A Attempt 4 - 2026-09-16

- Decision: `AUTHORIZED` as a new bounded fixture-only corrective attempt
  inside TASK-033. Attempts 1, 2, and 3 remain immutable `PARTIAL` evidence;
  none may be relabelled as Stage A acceptance.
- Pre-dispatch identity was rechecked: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, and existing
  protected/unrelated local state unchanged.
- The only authorized file is
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`.
  Correct the generated test data so the valid large-YAML record uses an
  existing v4 candidate extension (`.unity`) and its expected large-YAML route
  bucket matches the unchanged capability registry. In
  `MissingBucketCalibrationAndSyntheticInputAreInconclusive`, mutate exactly
  one ordinary route/size bucket to an otherwise valid, uncalibrated size;
  do not mutate every ordinary bucket into the same key. Preserve all six
  fixture names, the three TASK-032 adjacent checks, and the meaning/strength
  of every assertion. Do not change production adapter, schema, route,
  projection, calibration, or fail-closed code.
- Recompute the complete TASK-033 source snapshot, then run at most one pinned
  locked restore, exactly one serial `Release`/`win-x64 --no-restore` build,
  and only after build success exactly one
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input
  -HardTimeoutSeconds 600`. The selector must execute all six Stage A fixtures
  and retain the three-item TASK-032 adjacent check. Total budget is `<=600s`;
  stop at the first build, selector, ownership, evidence, cleanup, source-drift
  or timeout failure; no retry and no Attempt 5.
- No private Dataset read, Assets/Packages/source/`.meta` read, Unity/MCP,
  Runtime, Index, Full Rebuild, Forensic Capture, real resources, full
  regression, other suite, AIServer Memory/Wiki query, staging, commit, push,
  or protected-state cleanup/change.
- Append one immutable Attempt 4 Coder Result with attempt/run ID, branch,
  HEAD, source snapshot, exact changed file, command exit codes, six-fixture
  and adjacent counts, original errors, cleanup/evidence, NOT RUN scope,
  remaining risk, and `next_handoff` including dispatch status. Hand off to
  `resdb.verifier.deep` only if build and focused selector pass completely;
  otherwise return `PARTIAL` to User/Planner.
- Dispatch status: `pending_manual_relay`; the Codex cross-session transport is
  unavailable, so no Coder execution is claimed until the User relays the
  start instruction or the destination session confirms receipt.

### Coder Result - Stage A Attempt 4 - 2026-09-16

- Status: `PARTIAL`.
- Attempt identity:
  - branch: `codex/resdb-development`
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
  - validation run id: `20260916T053136492Z`
  - validation source snapshot SHA-256:
    `d738c34e7b3d3eb0badd84de0f5bc94ac857f631b5280a65c077409c07cc9a12`
- Scope change:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`
    only; the generated large-YAML fixture now uses the registered `.unity`
    extension, and the missing-calibration fixture changes exactly one
    ordinary bucket to an uncalibrated size. No production or assertion
    semantics were changed.
- Bounded validation (first selector failure stopped the attempt):
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `PASS`, exit `0`,
    warnings/errors `0/0`;
  - one `focused-rebuild-projection-input` selector: `FAIL`, exit `1`;
  - Stage A fixtures: `5/6`;
  - registered TASK-032 adjacent check: `3/3 PASS`;
  - elapsed time: `34787 ms`.
- Original selector error:
  - `owned_dataset_produces_bound_source_free_input_and_explicit_report`:
    `The explicit validated input did not remain bound through the projection
    report.`
  - The failure occurred in the existing valid-input report-binding assertion
    after the two authorized fixture corrections; no assertion was weakened.
- Cleanup and evidence:
  - canonical validation evidence status: `failure`;
  - owned validation run cleanup: `removed`;
  - cleanup error: `none`;
  - no retry, second selector, staging, commit, push, Unity/MCP, Runtime
    deployment, private Dataset access, source/`.meta` access, indexing, Full
    Rebuild, Forensic Capture, or other suite was performed.
- Protected and unrelated state: preserved; no protected local state was
  staged, cleaned, or modified.
- Next actor: `User/Planner`.
- Next action: review this final bounded partial result and decide whether a
  separately authorized scope is appropriate. Attempt 4 is not a stable pass
  and must not be handed to `resdb.verifier.deep`; no automatic Attempt 5 is
  started.

### Planner Authorization - Stage A Attempt 5 - 2026-09-16

- Decision: `AUTHORIZED` as one final bounded test-assertion correction inside
  TASK-033. Attempts 1 through 4 remain immutable `PARTIAL` evidence and must
  not be rewritten or relabelled.
- Pre-dispatch identity was rechecked: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, with existing
  protected/unrelated local state unchanged.
- The only authorized file is
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`.
  In the valid Dataset report-binding assertion, replace record-instance
  equality (`report.InputProjection == input`) with strict canonical content
  equality using the existing projection-input codec and digest. Preserve the
  independent source-snapshot, input-digest, decision/reason, publication, and
  cleanup assertions. The replacement must prove all durable fields and
  collection contents round-trip exactly; it must not merely remove or weaken
  the binding assertion.
- Do not change production runner/report code, Dataset adapter, codec/schema,
  route or bucket policy, calibration/projector behavior, failure semantics,
  fixture data, the other five Stage A fixtures, the three TASK-032 adjacent
  checks, or any unrelated assertion.
- Recompute the complete TASK-033 source snapshot, then run at most one pinned
  locked restore, exactly one serial `Release`/`win-x64 --no-restore` build,
  and, only if build succeeds, exactly one
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input
  -HardTimeoutSeconds 600`. The selector must execute all six Stage A fixtures
  and retain the three TASK-032 adjacent checks. Total budget is `<=600s`;
  stop at the first build, selector, ownership, evidence, cleanup, source-drift
  or timeout failure; no retry and no automatic Attempt 6.
- No private Dataset read, Assets/Packages/source/`.meta` read, Unity/MCP,
  Runtime, Index, Full Rebuild, Forensic Capture, real resources, full
  regression, other suite, AIServer Memory/Wiki query, staging, commit, push,
  or protected-state cleanup/change. Stage B remains unauthorized.
- Append one immutable Attempt 5 Coder Result with attempt/run identity, branch,
  HEAD, source snapshot, exact changed file, command exit codes, six-fixture
  and three-adjacent counts, original error if any, cleanup/evidence, NOT RUN,
  remaining risk, and `next_handoff` including dispatch status. Hand off to
  `resdb.verifier.deep` only if build and focused selector pass completely;
  otherwise return `PARTIAL` to User/Planner.
- Dispatch status: `pending_manual_relay`; the Codex cross-session messaging
  transport is unavailable, so no execution is claimed until User relay or
  destination-session receipt.

### Coder Result - Stage A Attempt 5 - 2026-09-16

- Status: `COMPLETE`.
- Attempt identity:
  - branch: `codex/resdb-development`
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
  - validation run id: `20260916T055736661Z`
  - validation source snapshot SHA-256:
    `1e48fe9149e392431504fa228a4074888788b8315eb66a03e30e155e55c018ee`
- Scope change:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`
    only; the valid Dataset report-binding fixture now verifies projection
    input digest equality and byte-for-byte canonical codec equality instead
    of record-instance equality. Independent source-snapshot, input-digest,
    decision/reason, publication, and cleanup assertions remain in place.
  - This immutable Result was appended to the task card. No production runner,
    report, adapter, codec/schema, route, bucket, calibration, or projection
    behavior changed.
- Bounded validation (one authorized chain, no retry):
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`
  - wrapper exit code: `0`;
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `PASS`, exit `0`,
    warnings/errors `0/0`;
  - one `focused-rebuild-projection-input` selector: `PASS`, exit `0`;
  - Stage A fixtures: `6/6 PASS`;
  - registered TASK-032 adjacent checks: `3/3 PASS`;
  - elapsed time: `43210 ms`.
- Cleanup and evidence:
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T055736661Z/result.json`;
  - evidence status: `success`;
  - owned validation run cleanup: `removed`;
  - cleanup error: `none`;
  - original error: `none`.
- NOT RUN: private Dataset access; Assets, Packages, source, or `.meta` reads;
  Unity/MCP; Runtime deployment; Project Service indexing; Full Rebuild;
  Forensic Capture; real resources; Stage B; other suites; full regression;
  performance tests; AIServer Memory/Wiki queries; staging; commit; push.
- Protected and unrelated state: preserved; no existing protected local state
  was staged, cleaned, reverted, or modified by this attempt.
- Remaining risk: acceptance is limited to the generated source-free Stage A
  fixtures and the registered TASK-032 adjacent checks. Private/real Dataset,
  Unity, runtime deployment, end-to-end indexing, and full-regression behavior
  remain unverified by contract.
- Next handoff:
  - owner: `resdb.verifier.deep`
  - action: verify the frozen Stage A scope against this stable source snapshot,
    including the canonical round-trip assertion and adjacent TASK-032 checks;
  - gate: build and focused selector passed completely with canonical evidence
    status `success` and owned-run cleanup `removed`;
  - dispatch_status: `pending_manual_relay` because no cross-session delivery is
    claimed from this Coder session.

### Planner Handoff - Stage A frozen review - 2026-09-16

- Status: `REVIEW`. Attempt 5 is admitted as the stable Coder snapshot; this is
  not a Planner acceptance verdict. Attempts 1 through 4 retain their immutable
  `PARTIAL` history and original errors.
- Admission binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `1e48fe9149e392431504fa228a4074888788b8315eb66a03e30e155e55c018ee`,
  staging empty. Canonical evidence command identity is
  `project-service-focused-rebuild-projection-input`, status `success`, elapsed
  `43210 ms`, original error `none`, cleanup `removed` / error `none`.
- Review the frozen TASK-033 Stage A source-free boundary only: strict reuse of
  Manifest/receipt/JSONL validation, coverage and Provider reconciliation,
  route/size bucket policy, source/config/profile/policy bindings, canonical
  input/report round-trip, missing-calibration and synthetic `INCONCLUSIVE`,
  ownership/cancellation/cleanup fail-closed behavior, six focused fixtures,
  and the three registered TASK-032 adjacent checks. Verify that Attempt 5's
  canonical byte/digest comparison closes the prior record-equality finding
  without weakening independent assertions.
- Do not expand into Stage B, private Dataset access, Assets/Packages/source or
  `.meta` reads, Unity/MCP, Runtime, Index, Full Rebuild, Forensic Capture,
  real-resource performance, other suites, full regression, implementation
  edits, staging, commit, push, or Coder dispatch. Reuse the stable Coder
  evidence unless a concrete identity or evidence inconsistency blocks review;
  do not rerun validation by default.
- Next actor: Verifier (`resdb.verifier.deep`). Next action: return one read-only
  frozen-scope PASS/FAIL/BLOCKED verdict with findings, exact identity/evidence
  binding, original errors if any, NOT RUN scope, and remaining Stage B risk to
  User/Planner. Stage B remains `NOT AUTHORIZED` regardless of this review.
- Dispatch status: `pending_manual_relay`; cross-session messaging transport is
  unavailable, so Planner records no delivery claim.

### Verifier Result - Stage A frozen review - 2026-09-16

- Verdict: `FAIL`; Attempt 5's prior record-equality finding is closed, but two
  frozen Stage A findings remain. This is a read-only result; Verifier changed
  no source, task evidence, staging, or protected local state.
- Evidence binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `1e48fe9149e392431504fa228a4074888788b8315eb66a03e30e155e55c018ee`,
  staging empty. Canonical evidence reported `success`, Stage A `6/6`, TASK-032
  adjacent `3/3`, original error `none`, and cleanup `removed` / error `none`;
  the owned run root was absent.
- `[P1]` Dataset route buckets are not equivalent to production routing. The
  adapter derives `large_yaml_v4` from extension capability, Provider class,
  and length threshold, while production first honors `off`/`manual_only` and
  then requires source-bound YAML prefix admission. The current Dataset input
  carries neither exact mode resolution nor prefix/admission evidence. It can
  therefore assign an ordinary production record to the v4 calibration and
  incorrectly emit `eligible_for_user_authorization`. This blocks Stage A and
  any Stage B or real-run qualification.
- `[P2]` Terminal cancellation is not closed. After the final mixed cell
  returns, `RebuildProjectionGateRunner` proceeds to projection/report
  persistence without observing cancellation again. The existing fixture only
  covers cancellation before adapter work and does not prove that a terminal
  cancellation cannot publish an eligible report.
- Attempt 5 canonical digest and byte-for-byte codec comparison correctly
  replaced record-instance equality; independent source snapshot, input
  digest, decision/reason, publication, and cleanup assertions remain. No
  assertion weakening was found for that prior issue.
- `NOT RUN`: restore/build/selector rerun; private Dataset; Unity/MCP; Runtime;
  Index; Full Rebuild; Forensic Capture; real-resource performance; other
  suites; full regression; source edits; staging; commit; push.
- Next actor: User/Planner. Next action: decide whether to authorize one bounded
  Stage A repair for P1 route-evidence fail-closed behavior and P2 terminal
  cancellation, followed by finding-only review. Stage B remains
  `NOT AUTHORIZED`; do not dispatch it under this result.

### Planner Authorization - Stage A Attempt 6 - 2026-09-16

- Decision: `AUTHORIZED` as one contiguous repair attempt for the two frozen
  Verifier findings. Attempts 1 through 5 and the frozen review remain
  immutable. This attempt is also the first bounded Coder/Verifier subagent
  workflow pilot; it does not change the task's product scope or authorization
  gates.
- Dispatch profile: `resdb.coder.deep`; dispatch mode: `subagent`; Stage B
  remains `NOT AUTHORIZED`.
- P1 closure requirement: a Dataset record must not be assigned to
  `large_yaml_v4` from extension, Provider, and size alone. Reuse an existing
  production-equivalent route/admission result or carry strict source-bound,
  sanitized evidence for every decision input that production routing uses,
  including effective v4 mode and YAML prefix admission. Missing, stale,
  inconsistent, `off`, `manual_only`, or non-admitted evidence must fail closed
  and must never produce `eligible_for_user_authorization`. Stage A must remain
  source-free and must not reopen source or `.meta` content.
- P2 closure requirement: after the final mixed-cell executor returns and
  before projection/report calculation or persistence, observe cancellation
  again. A cancellation at this terminal boundary must return the existing
  cancelled/fail-closed outcome, publish no eligible report, and preserve the
  established ownership and cleanup guarantees.
- Add deterministic focused fixtures that reproduce both findings, including
  production-route evidence that distinguishes admitted v4 from
  off/manual-only/non-admitted or missing evidence, and cancellation injected
  after the final executor result but before report publication. Preserve the
  existing six Stage A fixtures, the three TASK-032 adjacent checks, canonical
  digest/byte assertions, and all strict Dataset identity and cleanup checks.
- Authorized implementation surface is limited to the directly affected
  TASK-033 files: `RepresentativeProjectEntryComposer.cs`,
  `RebuildProjectionDatasetAdapter.cs`, `RebuildProjectionGate.cs`,
  `RebuildProjectionInputContractTests.cs`,
  `RebuildProjectionGateContractTests.cs`, and
  `docs/contracts/rebuild-projection-gate-v1.md` only when durable schema or
  decision semantics change. If another production file is required, stop and
  return the reason to User/Planner rather than expanding scope implicitly.
- Run one bounded validation chain only: recompute the complete TASK-033 source
  snapshot, use at most one pinned locked restore, exactly one serial
  `Release`/`win-x64 --no-restore` build, and only after build success one
  `focused-rebuild-projection-input` selector with the existing `600s` hard
  timeout. Stop at the first failure; no retry and no automatic Attempt 7.
- Do not access the private Dataset, enumerate or open Assets/Packages/source
  or `.meta` content, launch Unity/MCP/Runtime/Index/Full Rebuild/Forensic
  Capture, run full regression or unrelated suites, query AIServer
  Memory/Wiki, stage, commit, push, or clean protected/unrelated state.
- Append one immutable Attempt 6 Coder Result containing exact changed files,
  identity and source snapshot, validation commands and counts, original error,
  cleanup/evidence status, NOT RUN scope, remaining risk, and `next_handoff`.
  On a complete stable pass, hand off to a read-only
  `resdb.verifier.deep` subagent for finding-only review; otherwise return the
  bounded result to User/Planner.
- Dispatch status: `authorized_for_subagent_spawn`; no independent Coder
  session or manual relay is required for this pilot.

### Coder Result - Stage A Attempt 6 - 2026-09-16

- Status: `PARTIAL`.
- Attempt identity:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - validation run id: `20260916T070211289Z`;
  - validation source snapshot SHA-256:
    `ecaaf36acd8a0b11dfbf935583e3360982b2f033e159ffd180e25d5a555098a7`;
  - staging remained empty.
- Exact changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RepresentativeProjectEntryComposer.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionDatasetAdapter.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGate.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`;
  - `docs/contracts/rebuild-projection-gate-v1.md`;
  - this immutable Coder Result was appended to the task card.
- Implemented repair snapshot:
  - projection input schema `v2` now requires a canonical sanitized route-
    evidence binding to the locked records digest, settings digest, effective-
    profile digest, effective v4 mode, every indexed record, and the admitted-
    v4 count; a record binding hashes the canonical locked Dataset record but
    no path, GUID, source/meta digest, or raw record is persisted in the input;
  - `large_yaml_v4` is accepted only for an automatic-mode production
    candidate with matching source-bound admitted YAML-prefix evidence;
    missing, stale, inconsistent, `off`, `manual_only`, and non-admitted
    evidence fails closed before an eligible input is published;
  - the runner observes cancellation after the final mixed-cell result is
    validated and before projection/report calculation or persistence;
  - the existing six Stage A fixtures were retained and extended with the
    route-evidence and terminal-cancellation cases; the three TASK-032
    adjacent checks were retained.
- Bounded validation stopped at the first failure with no retry:
  - source snapshot recomputation: `PASS`, exit `0`;
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`;
  - wrapper exit code: `1`;
  - one pinned locked restore: `FAIL`, exit `1`;
  - serial `Release`/`win-x64 --no-restore` build: `NOT RUN`;
  - `focused-rebuild-projection-input`: `NOT RUN`;
  - Stage A fixtures: `0/6`, `NOT RUN`;
  - registered TASK-032 adjacent checks: `0/3`, `NOT RUN`;
  - elapsed time: `37312 ms`.
- Original error:
  - restore reported `NU1900` as an error because package vulnerability data
    could not load the service index at
    `https://api.nuget.org/v3/index.json`; the wrapper surfaced
    `dotnet failed with exit code 1.`
- Cleanup and evidence:
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T070211289Z/result.json`;
  - evidence status: `failure`;
  - owned validation run cleanup: `removed`;
  - cleanup error: `none`;
  - no retry, alternate restore/build, or selector was run.
- NOT RUN: build; six Stage A fixtures; three TASK-032 adjacent checks;
  private Dataset access; Assets, Packages, source, or `.meta` content reads;
  Unity/MCP; Runtime deployment; Project Service indexing; Full Rebuild;
  Forensic Capture; real resources; Stage B; other suites; full regression;
  performance tests; AIServer Memory/Wiki queries; staging; commit; push.
- Protected and unrelated state: preserved; no existing protected local state
  was staged, cleaned, reverted, or modified by this attempt.
- Remaining risk: the bounded repair is not compiled or selector-validated
  because the single authorized restore failed before build. Both frozen
  finding closures therefore remain unverified, and all private/real Dataset,
  Unity, runtime, indexing, and full-regression behavior remains unverified.
- Next handoff:
  - owner: `User/Planner`;
  - action: review this immutable bounded partial result and decide whether a
    separately authorized Attempt 7 may address the external restore failure
    and validate the unchanged repair snapshot;
  - gate: `resdb.verifier.deep` finding-only review is not authorized because
    build and focused selector did not run;
  - dispatch_status: `returned_to_user_planner`.

### Planner Authorization - Stage A Attempt 7 - 2026-09-16

- Decision: `AUTHORIZED` as a validation-only attempt for the unchanged
  Attempt 6 repair snapshot. Attempt 6 remains immutable `PARTIAL`; the
  external `NU1900` restore failure is not relabelled or removed.
- Dispatch profile: `resdb.coder.deep`; dispatch mode: `subagent`. The only
  permitted write is one append-only Attempt 7 result in this task card. No
  implementation, fixture, contract, script, configuration, or lock file may
  be modified.
- Pre-dispatch identity: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty. Before validation,
  recompute the complete TASK-033 source snapshot and require the frozen
  Attempt 6 implementation identity
  `ecaaf36acd8a0b11dfbf935583e3360982b2f033e159ffd180e25d5a555098a7`.
  If it differs for any implementation, fixture, contract, script,
  configuration, or lock input, stop and return the exact drift category to
  User/Planner without running validation.
- Run exactly one bounded wrapper chain:
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input
  -HardTimeoutSeconds 600`. It may perform at most one pinned locked restore,
  one serial `Release`/`win-x64 --no-restore` build, and, only after build
  success, one focused selector. Stop at the first restore, build, selector,
  evidence, ownership, cleanup, source-drift, or timeout failure. Do not retry,
  use an alternate feed, suppress `NU1900`, edit NuGet settings, or start an
  automatic Attempt 8.
- A stable Coder pass requires restore success, build exit `0` with zero
  warnings/errors, all Stage A fixtures passing, all three registered TASK-032
  adjacent checks passing, canonical evidence `success`, cleanup `removed`,
  and no source or lock drift. Append one immutable Result with exact identity,
  commands, exit codes, counts, original error, evidence/cleanup, NOT RUN,
  remaining risk, and `next_handoff`.
- On a stable pass, hand off automatically to a new read-only
  `resdb.verifier.deep` subagent for finding-only review of the original P1/P2
  and their immediate regression surface. On any failure, return directly to
  User/Planner and do not start Verifier.
- All prior boundaries remain: Stage B is `NOT AUTHORIZED`; no private Dataset,
  Assets/Packages/source/`.meta` reads, Unity/MCP/Runtime/Index/Full Rebuild,
  Forensic Capture, real resources, other suites, full regression, AIServer
  Memory/Wiki, staging, commit, push, or protected-state cleanup/change.
- Dispatch status: `authorized_for_subagent_spawn`.

### Coder Result - Stage A Attempt 7 - 2026-09-16

- Status: `COMPLETE`; the unchanged Attempt 6 repair snapshot produced one
  stable validation pass.
- Attempt identity:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - validation run id: `20260916T071919999Z`;
  - validation source snapshot SHA-256:
    `ecaaf36acd8a0b11dfbf935583e3360982b2f033e159ffd180e25d5a555098a7`;
  - staging remained empty; the complete snapshot, including all nine pinned
    lock files, matched the frozen Attempt 6 identity before and after the run.
- Implementation changed files: `none`; this append-only Result is the sole
  write made by Attempt 7.
- Bounded validation (one authorized wrapper chain, no retry):
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`;
  - wrapper exit code: `0`;
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `PASS`, exit `0`,
    warnings/errors `0/0`;
  - one `focused-rebuild-projection-input` selector: `PASS`, exit `0`;
  - Stage A fixtures: `6/6 PASS`;
  - registered TASK-032 adjacent checks: `3/3 PASS`;
  - elapsed time: `40320 ms`; original error: `none`.
- Evidence and cleanup:
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T071919999Z/result.json`;
  - evidence status: `success`; owned validation run cleanup: `removed`;
    cleanup error: `none`; owned run root is absent.
- NOT RUN: retry or alternate feed; NuGet settings edit or `NU1900`
  suppression; private Dataset; Assets, Packages, source, or `.meta` content
  reads; Unity/MCP; Runtime deployment; Project Service indexing; Full
  Rebuild; Forensic Capture; real resources; Stage B; other suites; full
  regression; performance tests; AIServer Memory/Wiki; staging; commit; push;
  protected-state cleanup or change.
- Remaining risk: acceptance remains limited to the generated source-free
  Stage A fixtures and three registered TASK-032 adjacent checks. Private/real
  Dataset, Stage B, Unity, runtime, indexing, Full Rebuild, performance, and
  full-regression behavior remain unverified and unauthorized where stated.
- Next handoff:
  - owner: a new read-only `resdb.verifier.deep` subagent;
  - action: perform finding-only review of the original P1/P2 closures and
    their immediate regression surface against this frozen identity/evidence;
  - gate: stable Coder pass complete with canonical evidence `success`, owned
    cleanup `removed`, and no source or lock drift;
  - dispatch_status: `authorized_for_parent_spawn`; Attempt 7 itself did not
    spawn or message another agent.

### Planner Handoff - Stage A Attempt 7 finding-only review - 2026-09-16

- Status: `REVIEW`. The unchanged Attempt 6 implementation snapshot is admitted
  using Attempt 7's stable validation evidence. This handoff is not an
  acceptance verdict and does not alter the immutable Attempt 6/7 results.
- Review binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `ecaaf36acd8a0b11dfbf935583e3360982b2f033e159ffd180e25d5a555098a7`,
  staging empty, evidence run `20260916T071919999Z`, status `success`, Stage A
  `6/6`, TASK-032 adjacent `3/3`, original error `none`, cleanup `removed`.
- Verify only the two frozen findings and immediate regression surface: P1
  production-equivalent v4 route evidence and fail-closed behavior for missing,
  stale, inconsistent, `off`, `manual_only`, and non-admitted evidence; P2
  cancellation after the final mixed-cell result but before report calculation
  or persistence. Confirm deterministic fixtures actually exercise those
  terminal branches without weakening existing Dataset identity, canonical
  binding, eligibility, ownership, or cleanup assertions.
- Reuse the stable Attempt 7 build/selector evidence unless a concrete identity
  or evidence inconsistency blocks review. Do not rerun restore, build, or
  tests by default, and do not expand into unrelated TASK-033 design review.
- Verifier is strictly read-only: do not modify source, task card, evidence,
  configuration, locks, staging, commits, or protected state; do not dispatch
  Coder. Return one consolidated PASS/FAIL/BLOCKED result to User/Planner with
  findings, exact binding, original error, NOT RUN, and remaining Stage B risk.
- Stage B and all private Dataset, Unity/MCP/Runtime/Index/Full Rebuild,
  Forensic Capture, real-resource performance, other suites, and full
  regression remain `NOT AUTHORIZED` or `NOT RUN`.
- Dispatch profile: `resdb.verifier.deep`; dispatch mode: `subagent`;
  dispatch status: `authorized_for_subagent_spawn`.

### Verifier Result - Stage A Attempt 7 finding-only review - 2026-09-16

- Verdict: `PASS`; original P1 and P2 are `CLOSED`. The read-only Verifier
  returned this report to Planner, who persists it here. Verifier made no
  source, task-card, evidence, staging, or protected-state writes.
- Review binding matched: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, recomputed source snapshot
  `ecaaf36acd8a0b11dfbf935583e3360982b2f033e159ffd180e25d5a555098a7`,
  staging empty, evidence run `20260916T071919999Z`, canonical command
  `project-service-focused-rebuild-projection-input`, evidence `success`,
  Stage A `6/6`, TASK-032 adjacent `3/3`, elapsed `40320 ms`, original error
  `none`, cleanup `removed` / error `none`; owned run root was absent.
- P1 `CLOSED`: the sanitized adapter requires route evidence before Dataset
  or output operations; the shared strict reader binds records, settings,
  effective profile and mode, and reconciles each canonical indexed record's
  hash, route, prefix admission, and complete coverage. Admitted v4 requires
  current capability/threshold, `automatic`, and `admitted`. Missing, stale,
  inconsistent, `off`, `manual_only`, or non-admitted evidence cannot publish
  eligible input. No real source or `.meta` reopening path was added.
- P2 `CLOSED`: cancellation is observed immediately after mixed-result
  validation and before projector/report construction or persistence. A
  deterministic fixture synchronously cancels when the ninth and final
  executor returns a valid result, then proves cancellation, no report
  creation/replacement, and owned-capture cleanup.
- Immediate regression checks: all six Stage A and three TASK-032 registered
  fixtures remain. Canonical digest/byte equality and independent source,
  input, decision/reason, publication, ownership, coverage, Provider, state,
  and cleanup assertions were not removed or weakened.
- Non-blocking `FOLLOW-UP`: the `records-mismatch` and `record-order` negative
  fixtures may now encounter record-evidence mismatch before EOF
  records-digest or canonical-order rejection. Those production guards remain
  unchanged, but these fixtures no longer independently prove their original
  error branches. A future focused test change can align negative evidence
  with the tested stream and assert the intended error category. No repair is
  dispatched under this review.
- Original errors: Attempt 7 `none`; Attempt 6's `NU1900` remains historical
  immutable `PARTIAL` evidence and was not relabelled.
- `NOT RUN`: restore/build/test reruns; private or real Dataset; resource
  source/`.meta`; Stage B; Unity/MCP; Runtime; Index; Full Rebuild; Forensic
  Capture; performance; other suites; full regression; edits; staging;
  commit; push; Coder dispatch.
- Remaining risk: availability and trust of real Dataset source-bound route
  admission evidence are not validated. Missing evidence must remain
  fail-closed; this PASS does not permit guessing a route, reopening resources,
  or starting a real rebuild.
- Completed: Attempt 7 finding-only review; this review stops here.
- Next handoff: owner `User/Planner`; action decide the next Stage B gate;
  gate `Stage A PASS, Stage B NOT AUTHORIZED`; dispatch status
  `returned_to_user_planner`.

### Planner Record - Subagent pilot result - 2026-09-16

- Stage A review result recorded as `PASS`; the two frozen findings are
  closed. Overall TASK-033 remains `DOING` because Stage B has not been
  authorized or executed. The non-blocking fixture FOLLOW-UP is recorded, not
  expanded into another repair attempt.
- The pilot completed parent dispatch, Coder validation, automatic result
  return, sequential read-only Verifier review, and final return to Planner
  without manual cross-session relay. Coder and Verifier both used
  `gpt-5.6-sol` / `high` with bounded context and a single-writer boundary.
- No global workflow change, Stage B dispatch, commit, or push is implied.
  Next actor: `User/Planner`; next action: align Stage B evidence availability,
  exact permitted reads, time bound, and authorization before any execution.

### Stage B Attempt 1 - authorized fail-closed preflight (2026-09-24)

- Status: `BLOCKED`; this attempt did not read the Dataset records stream.
- Authorized logical Dataset: the published Stage 4A representative Dataset
  for scope `Assets` with exclude `**/AIWork/**`; its manifest declares
  `135,588` records and a `61,201,068` byte records JSONL. Only the published
  manifest, capture receipt/status, records JSONL, and two capture-level
  projection artifacts were in scope. Output class was a source-free
  aggregate/input/report below the owned Project Service report root; hard
  bound was `600s`, with immediate stop on missing/stale evidence, drift,
  cancellation, I/O failure, or cleanup failure.
- The bounded command was started from the current source snapshot using the
  existing `rebuild-projection-execute` entry. It stopped before opening the
  records JSONL because the Dataset capture did not contain the required
  capture-level `projection-settings.json`; the corresponding
  `projection-route-evidence.json` was also absent. The persisted disposition
  is `BLOCKED` with reason `rebuild_projection_settings_invalid` and
  `eligible_for_user_authorization=false`.
- No `sanitized_aggregate`, projection input, or projection report was
  published. No Assets, Packages, source, `.meta`, Unity/MCP, Runtime,
  Index, Full Rebuild, or Forensic Capture operation was performed. No raw
  Dataset records, logical resource paths, resource GUIDs, private files, or
  content digests were copied into this task card or evidence.
- The missing artifacts cannot be synthesized from the Dataset counts or by
  reopening source files. They must come from a supported, source-bound route
  evidence/settings production step for the same immutable capture, with the
  existing fail-closed adapter unchanged.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to create one
  bounded prerequisite task that materializes and verifies the capture-level
  projection settings and production route evidence without reopening source,
  then resume Stage B once`; gate=`do not rerun Stage B or authorize a
  representative Full Rebuild while those artifacts are missing`;
  dispatch_status=`awaiting_prerequisite_decision`.

Completed: TASK-033 Stage B Attempt 1 stopped at the missing-evidence gate.
Next actor: User/Planner
Next action: decide the bounded route/settings evidence prerequisite.
