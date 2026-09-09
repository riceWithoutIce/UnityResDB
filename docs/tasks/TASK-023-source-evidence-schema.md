# TASK-023: Implement the Source Evidence schema boundary

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-021`, `TASK-022`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice changes the durable SQLite schema, immutable
  generation compatibility, incremental admission, atomic publication, and
  rollback behavior across the Aggregator and Project Service boundary.

## Objective

Implement the first durable Source Evidence schema and the migration boundary
required by Fast Full Rebuild, without implementing any optimized source lane.

Newly built generations use SQLite schema identity
`external-fact-staging-v5` and `PRAGMA user_version=5`. Every asset row carries
strict source-integrity evidence. Existing v4 generations remain available for
read-only queries, but they cannot be used as an incremental baseline for a v5
candidate. The first v5 publication must therefore be a complete, atomically
published Full Rebuild candidate.

## Frozen Design

- Keep SQLite `application_id` unchanged. The new staging and published schema
  identity is exactly `external-fact-staging-v5`, with `user_version=5`.
- Add these required per-asset fields:
  - `source_evidence_kind`
  - `source_evidence_digest`
  - `source_length`
- A valid v5 asset accepts exactly two Source Evidence kinds:
  `content_sha256_v1` and `strong_identity_v1`.
- `source_evidence_digest` is exactly 64 lowercase hexadecimal characters and
  is the SHA-256 owned by the selected Evidence kind.
- `source_length` is the exact non-negative source length observed for the same
  stable source identity. It is not bytes read, a prefix length, or an estimate.
- `strong_identity_prefix_v1` is diagnostic-only. It cannot be stored as a
  valid v5 asset, promoted into a valid candidate, or published in a valid
  generation.
- Source Evidence describes source integrity and stability. It remains
  semantically and structurally separate from graph `reference_evidence`, which
  continues to describe where a reference was observed and what it targets.
- Source Evidence participates in deterministic logical-content hashing and
  immutable generation validation. A change to kind, digest, or source length
  changes the generation's logical identity.
- Existing full-content source routes may transitionally emit
  `content_sha256_v1` using their real complete source SHA-256 and observed
  length. This is schema adoption only and must not be presented as a read,
  Parser, scheduling, or performance optimization.
- v4 generations remain read-only query compatible. Readers must recognize the
  v4 identity/version and serve their existing graph/query semantics without
  requiring or inventing the three v5 fields.
- No active generation is upgraded in place. No missing Evidence value is
  guessed or backfilled, and v4 and v5 asset records are never mixed in one
  incremental candidate.
- An incremental request whose selected baseline is v4 returns the stable
  machine-readable result code `source_evidence_full_rebuild_required`. It must
  do so before copying baseline rows or publishing a candidate, while leaving
  the v4 active pointer, database, manifest, and query availability unchanged.
- A complete Full Rebuild may build a fresh v5 candidate while v4 remains
  active. Only a fully validated v5 candidate may atomically replace the active
  pointer through the existing immutable publication protocol.
- Failure, cancellation, malformed Evidence, schema mismatch, validation
  failure, or publication uncertainty before the atomic switch leaves the v4
  generation active and readable.
- After a valid v5 generation is active, v5-to-v5 incremental operation remains
  allowed under the existing baseline, validation, rollback, and publication
  rules.

## Scope

- Add `docs/contracts/source-evidence-schema-v1.md` as the normative schema and
  migration contract.
- Update the Fact Aggregator contracts, SQLite schema, strict inspection,
  logical-content hashing, baseline admission, immutable publication, and
  directly affected query projections for v5 Source Evidence.
- Update the minimal Project Service and Worker integration needed to supply
  transitional `content_sha256_v1` evidence and to return
  `source_evidence_full_rebuild_required` for a v4 incremental baseline.
- Preserve a version-aware read-only query path for valid published v4
  generations.
- Add one deterministic `focused-source-evidence-schema` fixture selector and
  its minimal dispatch. The suite owns only schema validation, v4/v5 migration,
  atomic publication, rollback continuity, and query compatibility cases.
- Append concise, sanitized Coder and Verifier results to this task card without
  overwriting prior entries.

## Constraints

- Do not implement TASK-024 through TASK-028. In particular, do not add the
  identity-only lane, ordinary-YAML single-stream route, Source Epoch,
  capacity governor, projection gate, extension UI, or user settings.
- Do not redesign, expand, activate, or benchmark the large-YAML strategy.
- Do not change source classification, Parser behavior, Worker/Parser counts,
  range sizing, scheduling, queue capacity, transaction cadence, heartbeat
  cadence, retry policy, or performance thresholds.
- Do not treat `content_sha256_v1` emission from an existing full-read route as
  a Fast Full Rebuild performance improvement.
- Do not weaken complete graph semantics, provisional Fact isolation, single
  SQLite Writer ownership, validation, cancellation, cleanup, immutable
  publication, or recovery.
- Strict readers and publishers reject missing, unknown, duplicate,
  noncanonical, malformed, out-of-range, or contradictory Source Evidence.
  They must not silently coerce legacy or invalid data into v5.
- Use generic library wording only. Do not persist a consumer name, machine
  path, private resource identity, source content, run ID, or environment data.
- Do not query AIServer Memory or Wiki for this task.
- Do not launch Unity, create a Unity project, start a background Unity process,
  or use, reconnect, or reconfigure Unity MCP. Notify the User if an unexpected
  Unity prerequisite appears.
- Do not deploy Runtime, read real or representative assets, execute Full
  Rebuild or Forensic Capture, run performance tests, or run a full regression.
- Do not commit, stage, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, historical task-card, and
  unrelated dirty state.

## Non-goals

- Reducing source bytes read or rebuild elapsed time.
- Producing `strong_identity_v1` from a production source lane; TASK-023 only
  makes it a valid durable v5 kind and covers it with generated fixtures.
- Accepting `strong_identity_prefix_v1` in any valid generation.
- Migrating, rewriting, deleting, or backfilling an existing v4 generation.
- Changing graph `reference_evidence` semantics or its ownership.
- Unity, MCP, Runtime deployment, real-resource, large-resource, Full Rebuild,
  performance, or release acceptance.

## Acceptance Criteria

- [ ] Fresh databases use `external-fact-staging-v5`, `user_version=5`, and
  required strict per-asset Source Evidence fields while retaining the existing
  SQLite application identity and graph tables.
- [ ] Canonical generated rows for `content_sha256_v1` and
  `strong_identity_v1` validate, round-trip, inspect, hash, and publish without
  losing kind, digest, or source length.
- [ ] Missing or unknown kinds, `strong_identity_prefix_v1`, malformed or
  non-lowercase digests, negative or overflowing lengths, missing fields, and
  contradictory values fail closed before valid publication.
- [ ] Source Evidence is included in deterministic logical-content identity and
  remains separate from graph `reference_evidence` in storage, models, queries,
  and validation.
- [ ] Existing full-content synthetic routes emit `content_sha256_v1` bound to
  their actual complete source SHA-256 and observed source length, without
  changing their read behavior.
- [ ] A valid v4 published generation remains readable through existing
  read-only query flows, with no fabricated v5 Source Evidence.
- [ ] A v4-backed incremental request returns
  `source_evidence_full_rebuild_required` and leaves the active pointer and all
  immutable v4 generation files byte-for-byte unchanged and queryable.
- [ ] A complete synthetic v4-to-v5 Full Rebuild candidate switches the active
  pointer exactly once only after v5 validation; the old v4 generation remains
  immutable and available to already pinned readers.
- [ ] Injected failure and cancellation before the switch leave v4 active and
  readable, publish no mixed/partial v5 generation, and clean or retain staging
  only according to the existing recovery contract.
- [ ] A valid v5 generation can be used as the baseline of a v5-to-v5 synthetic
  incremental publication, while every v4/v5 mixing attempt is rejected.
- [ ] Existing result-v3, lifecycle, timing, measurement, acknowledgement,
  claim-retirement, and production-outcome semantics are not changed by an
  invalid or incompatible Source Evidence input.
- [ ] The focused build and synthetic fixtures pass without Unity, Runtime
  deployment, real assets, a real Full Rebuild, performance tests, or full
  regression.

## Verification

- Build the affected validation harness in `Release` for `win-x64` with the
  locked toolchain, `--no-restore`, isolated artifacts, one MSBuild node, and
  shared compilation disabled.
- Run exactly one deterministic `focused-source-evidence-schema` suite.
- The suite covers both valid Evidence kinds; strict invalid-value matrices;
  deterministic logical hashing; graph-Evidence separation; v4 read-only query;
  v4 incremental rejection; successful atomic v4-to-v5 publication; injected
  failure and cancellation before switch; pinned v4-reader continuity; and
  successful v5-to-v5 incremental publication.
- Use only generated bounded SQLite databases and synthetic source identities.
  Do not create a Unity project or read repository/consumer assets as fixtures.
- Run `git diff --check` only over the task's declared changed files.
- Coder and Verifier each stop before starting another check when focused
  verification reaches 10 minutes and report `PARTIAL`; do not retry silently.
- Existing full Fact Aggregator contracts, full Project Service contracts,
  unrelated focused suites, Unity tests, Unity/MCP, Runtime deployment, real
  Full Rebuild, representative resources, performance matrices, and full
  regression are `NOT RUN`.

## Result

Coder and Verifier append concise changed-file, focused-verification, original
error, and remaining-risk results here. Existing entries are not overwritten.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: implement only the frozen TASK-023 schema and migration scope, run the
  listed focused verification, append the Coder result, and hand the stable
  snapshot directly to `resdb.verifier.deep`.

### Coder Result - 2026-09-09

- Result: `PARTIAL`. Source identity is HEAD
  `d2aecb0962bdc59fa9789f3fdbd1438d10aa696a`; implementation remains a dirty,
  unstaged, uncommitted snapshot and the task remains `DOING`.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/README.md`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ContractTestSuite.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ImmutableGenerationPublisher.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/README.md`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalQueryContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEvidenceSchemaContractTests.cs`
  - `docs/contracts/index-worker-control-v1.md`
  - `docs/contracts/source-evidence-schema-v1.md`
  - `docs/tasks/TASK-023-source-evidence-schema.md`
- Implemented snapshot: fresh candidates use `external-fact-staging-v5` and
  `user_version=5`; every asset requires one of the two durable Evidence kinds,
  a lowercase SHA-256 digest, and non-negative exact source length. Existing
  complete-read Worker paths emit `content_sha256_v1` from their already
  observed complete source SHA-256 and manifest length. The fields participate
  in logical hashing and remain absent from graph `reference_evidence`.
- Compatibility snapshot: immutable v4 control/database identities are accepted
  only by version-aware read-only inspection/query. Non-Full Worker admission
  and Aggregator baseline attachment reject v4 before row copy with
  `source_evidence_full_rebuild_required`; Full construction does not attach
  the old baseline. New publication remains v5-only while the existing atomic
  pointer and pinned-reader behavior is retained. v5 baselines remain eligible.
- Locked Release build used `--no-restore`, one MSBuild node, disabled build
  servers/shared compilation, and isolated temporary artifact roots. First
  build exited `1` with two `CS0117` errors because the focused fixture used a
  nonexistent `ManifestReconcileMode.Incremental`; both sites now use the
  existing non-Full `Targeted` mode. The correction build exited `0` with
  `0` warnings and `0` errors.
- The single authorized `focused-source-evidence-schema` run exited `1` with
  `4/7`. All three failures had the same original error:
  `SQLite Error 1: 'no such table: provisional_reference_facts'` while
  inspecting the generated v4 fixture. The fixture omitted that empty legacy
  table; the final source snapshot adds its bounded schema. Per the exact-once
  rule, the suite was not rerun, so the corrected final snapshot has no passing
  focused migration evidence yet.
- Targeted `git diff --check` for all tracked changed files exited `0`. The
  first no-index check for new files exited `1` only because of the workspace
  line-ending warning; the command-level `core.autocrlf=false` check exited `0`
  for all three new files. Repository configuration was not changed.
- NOT RUN: a second focused suite, full Fact Aggregator or Project Service
  contracts, unrelated focused suites, Unity/Unity MCP, Runtime deployment,
  Full Rebuild, real or representative assets, performance tests, and full
  regression.
- Protected Fixture, package/settings/bootstrap, generated-evidence, historical
  task-card, and unrelated dirty state were neither scanned nor modified,
  cleaned, staged, committed, or pushed. The staging area remains empty.
- Remaining risk: the final v4 fixture correction and therefore v4 read-only
  query, v4 incremental rejection, atomic v4-to-v5 switch, cancellation/failure
  continuity, and v5-to-v5 baseline cases have not run on the final source
  snapshot. They are implemented but cannot be accepted from this attempt's
  `4/7` evidence.
- Next actor: `User` / Planner.
- Next action: authorize one new bounded attempt to rebuild the final snapshot
  and run `focused-source-evidence-schema` once. Only after that evidence passes
  should the snapshot be handed to `resdb.verifier.deep`.

### Planner Recheck Authorization - 2026-09-09

- User decision: authorize one new bounded Coder attempt against the final
  TASK-023 source snapshot. The prior `PARTIAL` result remains immutable.
- Run only the final locked `Release` build and exactly one
  `focused-source-evidence-schema` suite. Do not run any adjacent, full, Unity,
  Runtime, real-resource, performance, or later-task validation.
- Do not broaden implementation. If the final fixture correction compiles and
  the focused suite passes, append the new evidence and hand the stable snapshot
  to `resdb.verifier.deep`. If either check fails or reaches the task time bound,
  stop immediately and report the original error as `FAIL` or `PARTIAL` without
  retrying.
- No commit, staging, push, Unity/MCP operation, Runtime deployment, or protected
  state change is authorized.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: execute the bounded recheck attempt above and report its result.

### Coder Recheck Result - 2026-09-09

- Result: `COMPLETE` for the authorized bounded recheck. The prior `PARTIAL`
  result remains unchanged. Source identity is HEAD
  `d2aecb0962bdc59fa9789f3fdbd1438d10aa696a` with the TASK-023 implementation
  retained as a dirty, unstaged, uncommitted snapshot.
- Final locked Harness `Release` build for `win-x64` used `--no-restore`, one
  MSBuild node, disabled build servers/shared compilation, and the existing
  isolated temporary artifact roots. It exited `0` with `0` warnings and `0`
  errors.
- The exactly-one authorized `focused-source-evidence-schema` run exited `0`
  with `7/7` fixtures. This final run covers both v5 Evidence kinds, strict
  invalid values, logical hashing and graph separation, v4 read-only query,
  v4 incremental rejection, pre-switch failure/cancellation continuity,
  atomic v4-to-v5 publication with a pinned v4 reader, and v5-to-v5 baseline
  publication.
- No source implementation changed during this recheck. No adjacent or full
  suite, Unity/Unity MCP, Runtime deployment, Full Rebuild, real or
  representative resource read, performance test, or later-task validation
  was run.
- No file was staged, committed, or pushed. Protected and unrelated dirty state
  remains outside this attempt.
- Remaining risk: full Aggregator/Project Service regression and runtime/Unity
  acceptance remain `NOT RUN` by the frozen TASK-023 boundary. They are not
  evidence for this schema slice.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a read-only frozen-scope review of TASK-023 and the final
  `7/7` source-bound evidence; do not expand into adjacent tasks or excluded
  validation.

### Planner Consolidated Verifier Disposition - 2026-09-09

- Verifier verdict: `FAIL`. TASK-023 remains `DOING`; the Coder's final build
  and `7/7` focused result do not close the task.
- Confirmed P1/blocking finding: the external published-generation backend
  correctly reads a valid v4 generation but reconstructs the comparison control
  document with the current v5 staging schema constant instead of the schema
  returned by the published generation. A valid v4 active pointer therefore
  compares unequal and the normal external query/status path reports the
  generation as unavailable.
- Acceptance impact: this violates the frozen v4 read-only query compatibility
  requirement. The existing focused v4 case validates the publisher/database
  layer directly and does not enter `ExternalProjectQueryManager.Open`, so its
  PASS does not cover the failing user-facing query path.
- Proposed repair scope: source the reconstructed descriptor's staging schema
  from the validated published generation, while retaining the existing
  whole-descriptor change-during-validation guard. Add a deterministic v4 case
  that enters the external query manager/backend and proves normal query/status
  availability; retain v5 success and descriptor-mismatch refusal as adjacent
  assertions.
- Proposed verification: one final locked `Release` build and exactly one
  `focused-source-evidence-schema` run, followed by a Verifier recheck limited
  to this finding, the new manager-level v4 fixture, v5 adjacency, and the
  source-bound build/result evidence.
- Exclusions remain unchanged: no full regression, unrelated focused suite,
  Unity/MCP, Runtime deployment, real resources, Full Rebuild, performance work,
  later task, commit, staging, or push.
- Next actor: `User` / Planner.
- Next action: decide whether to authorize the bounded repair above. No Coder
  dispatch is authorized by this disposition alone.

### Planner Repair Authorization - 2026-09-09

- User decision: authorize the bounded repair of the confirmed v4 external
  query compatibility finding. The prior Coder and Verifier results remain
  immutable.
- Repair only the published-generation descriptor reconstruction so it retains
  the validated generation's actual staging schema while preserving the full
  change-during-validation comparison guard.
- Add only the manager/backend-level v4 read-only query fixture and its directly
  adjacent v5 success and descriptor-mismatch assertions.
- Run one final locked `Release` build and exactly one
  `focused-source-evidence-schema` suite. Stop on failure or the existing time
  bound without retrying or broadening validation.
- Do not run full or unrelated suites, Unity/MCP, Runtime deployment, real
  resources, Full Rebuild, performance work, or later tasks. Do not stage,
  commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: implement the authorized repair, append a sanitized Coder repair
  result, then hand the stable snapshot directly to `resdb.verifier.deep` for a
  finding-only recheck.

### Coder Repair Result - 2026-09-09

- Result: `COMPLETE` for the single authorized P1 repair. Source identity is
  HEAD `d2aecb0962bdc59fa9789f3fdbd1438d10aa696a`; TASK-023 remains a dirty,
  unstaged, uncommitted snapshot and all earlier results remain unchanged.
- Changed repair files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalProjectQueryManager.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEvidenceSchemaContractTests.cs`
  - `docs/tasks/TASK-023-source-evidence-schema.md`
- `PublishedExternalGenerationQueryBackend.Open` now reconstructs its comparison
  descriptor with `published.StagingSchema`, the schema from the already
  validated immutable generation. The full record comparison against the
  originally observed active descriptor remains unchanged, so any other
  descriptor drift during validation is still rejected.
- The new manager/backend fixture enters the normal
  `ExternalProjectQueryManager` status path for a generated v4 publication and
  proves it remains available with its generation and asset count. The same
  path is asserted for v5, and a well-formed logical-content descriptor mismatch
  passed directly to the backend remains rejected by the complete comparison.
- The one final locked Harness `Release` build for `win-x64` used
  `--no-restore`, one MSBuild node, disabled build servers/shared compilation,
  and the existing isolated temporary artifact roots. It exited `0` with `0`
  warnings and `0` errors.
- The exactly-one `focused-source-evidence-schema` run exited `0` with `8/8`
  fixtures. No retry or additional validation was run.
- Original errors in this repair attempt: none.
- NOT RUN: all other focused/full suites, Unity/Unity MCP, Runtime deployment,
  Full Rebuild, real or representative resources, performance work, and later
  tasks.
- No file was staged, committed, or pushed. Existing protected and unrelated
  dirty state remains outside this repair.
- Remaining risk: full query/Project Service regression and Runtime/Unity
  acceptance remain `NOT RUN` by the frozen repair boundary; they are not
  claimed by this evidence.
- Next actor: `resdb.verifier.deep`.
- Next action: recheck only the original v4 external-query finding, the v5
  adjacency, descriptor-drift rejection, and this source-bound build/focused
  evidence. Do not expand into a new audit.

### Planner Final Disposition - 2026-09-09

- Final verdict: `PASS`; TASK-023 is `DONE`.
- The finding-only Verifier recheck closed the original P1: both valid v4 and
  v5 publications remain available through the normal external query/status
  path, while a changed generation descriptor still fails closed.
- Accepted source-bound evidence is the final locked `Release` build with zero
  warnings/errors and the single focused repair run with `8/8` fixtures. The
  earlier `PARTIAL`, original SQLite fixture error, initial Verifier `FAIL`, and
  repair authorization remain immutable history.
- No additional finding was identified within the authorized recheck scope.
  Full regression, Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  performance work, and later tasks remain `NOT RUN` and are not implied by this
  schema-slice acceptance.
- Source and documentation remain unstaged and uncommitted. No protected or
  unrelated state is authorized for staging by this disposition.
- Next actor: `Planner` / `User`.
- Next action: decide whether to persist the exact TASK-023 slice, then align
  TASK-024 without entering its implementation automatically.
