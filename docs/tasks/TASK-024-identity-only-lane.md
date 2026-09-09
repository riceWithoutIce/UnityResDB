# TASK-024: Implement the identity-only source lane

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-021`, `TASK-022`, `TASK-023`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice replaces a production Worker read route while
  preserving durable v5 Evidence, graph completeness, stability validation,
  cancellation, resource ownership, and rollback behavior.

## Objective

Implement the first production identity-only lane for `code_target` and
`opaque` resources. The Worker must no longer read those source bodies merely
to hash or classify them. It must instead derive `strong_identity_v1` from the
frozen strong file identity while continuing to read, hash, and parse the
associated `.meta` exactly once within this Worker route.

This task is a correctness-preserving source-I/O reduction. It does not change
ordinary or large Unity YAML processing, add a new scheduler, or claim the
overall Fast Full Rebuild performance target.

## Frozen Design

### Classification

- Classification is deterministic and case-insensitive by extension before a
  source body is opened.
- `.cs`, `.shader`, and `.lua` are `code_target`.
- `.luac`, ordinary binary resources, and every other resource that is not an
  allowlisted YAML candidate are `opaque`.
- `code_target` and `opaque` use the same identity-only source-read boundary.
  Their graph coverage remains distinct where the existing model requires it.
- Lua source content, dynamic references, strings, and configuration semantics
  are not parsed or indexed.
- `yaml_candidate` classification and processing remain unchanged in this task.

### Identity-only route

For each admitted `code_target` or `opaque` record, the route must:

1. Validate the manifest record, normalized logical path, and resolved physical
   path using the existing path-containment and anti-reparse boundaries.
2. Open or capture the source through a handle/path boundary that can provide
   the complete strong identity without calling source-body `Read` or
   `ReadAsync`.
3. Capture the exact strong identity fields required by
   `strong_identity_v1`: volume serial, 128-bit file ID, creation/write/change
   UTC ticks, source length, and delete-pending state.
4. Read the associated `.meta` body exactly once within this route. The same
   bytes own strict meta parsing, complete meta SHA-256, GUID ownership, and
   external-object reference extraction.
5. Revalidate source and `.meta` strong identity after meta processing. Any
   drift, replacement, deletion, path escape, or identity mismatch fails the
   record closed.
6. Hash the exact canonical `strong_identity_v1` preimage frozen by
   `docs/contracts/fast-full-rebuild-v1.md` and emit the resulting lowercase
   SHA-256 as the source Evidence digest.
7. Emit the complete v5 Asset Identity and all meta-owned reference evidence
   only after final validation succeeds.
8. Dispose every handle, stream, hash owner, and temporary buffer on success,
   failure, exception, and cancellation.

No identity-only success path may read even a prefix of the source body.

### v5 compatibility field

- A `strong_identity_v1` row stores the strong-identity digest in
  `source_evidence_digest`.
- The existing required `source_sha256` column is retained as a v5 structural
  compatibility slot. For a `strong_identity_v1` row it must exactly mirror
  `source_evidence_digest`; it does not claim to be a content hash.
- Strict validation, inspection, logical hashing, baseline copy, publication,
  and query projection must enforce that equality for `strong_identity_v1`.
- `content_sha256_v1` semantics remain unchanged: `source_sha256` and
  `source_evidence_digest` both contain the actual complete-content SHA-256.
- Update the normative Source Evidence contract so consumers cannot interpret
  the compatibility slot as source content for `strong_identity_v1`.
- Do not introduce schema v6 and do not add another complete source read to
  populate the compatibility slot.

### Failure policy

- If a complete strong identity cannot be obtained or revalidated, fail the
  Fast route closed and preserve the previous active generation.
- Do not fall back to weak identity, timestamps alone, path-only identity, a
  source prefix read, or a complete source read.
- Do not implement or persist a `strong_identity_prefix_v1` diagnostic receipt
  in this first production lane. That remains optional future work.
- Source or meta drift, malformed meta, missing required meta evidence,
  cancellation, capacity failure, and publication failure remain terminal for
  the candidate under the existing rollback contract.
- Partial facts or identity records must remain provisional and must never be
  visible through the active generation.

### Capacity, concurrency, and telemetry

- Reuse the Worker's existing bounded record-processing loop. Do not create a
  new thread pool, task fan-out policy, Worker count, Parser count, or user
  concurrency setting.
- Identity-only work does not acquire Parser concurrency and must not increment
  Parser-active or Parser-maximum concurrency metrics.
- Content-read capacity is charged only for bytes actually read. Within this
  route that means the `.meta` content bytes, not the source logical length.
- `source_length` remains the exact logical file length used by Source Evidence
  and accounting. It must not be treated as content bytes read and must not be
  rejected by the legacy `MaximumSourceBytes` content-read guard.
- Existing global memory, open-handle, path, cancellation, database, staging,
  and publication limits remain enforced.
- Existing Worker performance evidence must report zero source-body read bytes
  for successful `code_target` and `opaque` records while retaining real meta
  read bytes and source logical length.

## Scope

- Update the Stable Reader classification and strong-identity support required
  by the production identity-only boundary.
- Update the Project Service Index Worker routing, resource admission,
  telemetry, v5 Asset Identity construction, meta reference propagation, and
  directly affected rollback/cleanup behavior.
- Update strict v5 Source Evidence validation and query projection only where
  required to define and enforce the `source_sha256` compatibility-slot rule.
- Update `docs/contracts/source-evidence-schema-v1.md` with that rule; keep the
  existing canonical `strong_identity_v1` preimage unchanged.
- Add one deterministic `focused-identity-only-lane` fixture selector and its
  minimal dispatch.
- Append concise, sanitized Coder and Verifier results to this task card without
  overwriting prior entries.

## Constraints

- Preserve complete `.meta` graph semantics, GUID ownership, external-object
  references, provisional Fact isolation, one SQLite Writer, atomic immutable
  publication, cancellation, recovery, and old-generation query availability.
- Do not change the `strong_identity_v1` canonical preimage or digest encoding.
- Do not alter the YAML allowlist, YAML Parser, ordinary-YAML route, large-YAML
  route, Provider selection, Parser/Worker counts, transaction cadence,
  heartbeat cadence, retry policy, or performance thresholds.
- Do not implement Source Epoch convergence, the Global Capacity Governor, the
  projection gate, extension UI, or user-configurable resource classification.
- Do not make an end-to-end claim that `.meta` is read once across manifest
  capture and Worker execution. This task owns one complete `.meta` read within
  the identity-only Worker route; cross-stage deduplication belongs to
  `TASK-026`.
- Generated large-file fixtures must be bounded and must not allocate or write
  a real multi-gigabyte payload.
- Use generic library wording only. Do not persist a consumer name, machine
  path, private resource identity, source content, run ID, or environment data.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch Unity, create a Unity project, start a background Unity process,
  or use, reconnect, or reconfigure Unity MCP. Notify the User if an unexpected
  Unity prerequisite appears.
- Do not deploy Runtime, read real or representative assets, execute Full
  Rebuild or Forensic Capture, run a performance matrix, or run a full
  regression.
- Do not commit, stage, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, historical task-card, and
  unrelated dirty state.

## Non-goals

- Optimizing or changing ordinary or large Unity YAML.
- Parsing source-level references from C#, ShaderLab, Lua, compiled Lua, or
  binary content.
- Adding an identity degradation or source-content fallback.
- Implementing new Worker/Parser concurrency or exposing a concurrency setting.
- Deduplicating `.meta` reads across Dataset Manifest and Worker stages.
- Proving the `<=600s` representative Full Rebuild target.
- Unity, MCP, Runtime deployment, real-resource, large-resource, Full Rebuild,
  performance-matrix, or release acceptance.

## Acceptance Criteria

- [ ] `.cs`, `.shader`, and `.lua` classify as `code_target`; `.luac` and
  representative binary/unknown extensions classify as `opaque`; existing YAML
  classifications remain unchanged.
- [ ] Successful `code_target` and `opaque` processing performs exactly zero
  source-body read bytes, does not invoke a content Provider or Parser, and
  records exact source logical length from the strong identity.
- [ ] The route reads `.meta` content exactly once, computes its actual complete
  SHA-256 from those bytes, preserves GUID ownership and external-object
  references, and validates final meta identity without a second complete read.
- [ ] `strong_identity_v1` matches fixed canonical vectors for the frozen
  preimage, including unsigned volume serial, high-then-low 128-bit file ID,
  signed UTC ticks, nonnegative length, delete-pending, LF-only layout, and the
  final LF.
- [ ] A v5 identity-only row emits `source_evidence_kind=strong_identity_v1`,
  exact source length, and equal `source_evidence_digest`/`source_sha256` values;
  strict validation rejects a mismatch.
- [ ] An oversized logical or bounded sparse opaque fixture passes identity and
  admission without source content allocation or rejection by the legacy
  source-content byte limit; only actual meta content bytes are charged.
- [ ] Missing strong identity, weak-only identity, source/meta drift, path
  escape, replacement, cancellation, malformed meta, or injected failure fails
  closed, releases all owned resources, leaves no promoted partial facts, and
  preserves the previous active generation.
- [ ] Identity-only records do not change Parser concurrency metrics. Worker
  telemetry reports zero source read bytes, real meta read bytes, and the exact
  logical source length without conflating those values.
- [ ] Adjacent YAML fixtures retain their existing content-read, Evidence,
  Parser, capacity, and publication behavior.
- [ ] The affected Release build and the single
  `focused-identity-only-lane` suite pass with no warning or error.

## Verification

- Build the affected validation harness in `Release` for `win-x64` with the
  locked toolchain, `--no-restore`, isolated artifacts, one MSBuild node, and
  shared compilation disabled.
- Run exactly one deterministic `focused-identity-only-lane` suite.
- The suite must use bounded generated fixtures and direct read/capacity probes;
  it must not inspect real project resources or create a large payload.
- Expected duration: `<= 10 minutes`; stop and notify the User if the bound is
  reached. Do not retry automatically.
- Adjacent regression coverage is limited to YAML route non-regression inside
  the same focused selector.
- Do not request or run a full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
and remaining-risk results here.

### Coder Result - 2026-09-09 - PARTIAL

- source_sha: `b73be12ccc1a02bdfa2a6aafd246608efaa903f6`
- source_state: `dirty-protected`; pre-existing local state was preserved and
  the staging area remained empty
- changed_files:
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/IdentityOnlyAssetReader.cs`
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/MetaFirstCoordinator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/StableFileReader.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerIdentityOnlyLaneContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEvidenceSchemaContractTests.cs`
  - `docs/contracts/source-evidence-schema-v1.md`
- implementation_snapshot:
  - adds case-insensitive `.lua` code-target classification, canonical
    `strong_identity_v1` hashing, and a source-handle lease that performs no
    source-body read
  - routes `code_target` and `opaque` before Parser accounting, charges only
    actual meta content bytes, reads and parses meta once, revalidates strong
    source/meta identity, and preserves meta external-object evidence
  - requires both durable v5 Evidence kinds to mirror
    `source_evidence_digest` into the structural `source_sha256` slot
  - adds the deterministic `focused-identity-only-lane` selector and bounded
    generated fixtures for classification, canonical vectors, read ownership,
    failure cleanup, publication/rollback, path escape, cancellation, capacity,
    and adjacent YAML behavior
- validation:
  - locked Release `win-x64` build with `--no-restore`, isolated output, one
    MSBuild node, disabled build parallelism/shared compilation, and validation
    harness enabled: exit `1`; `0` warnings, `3` errors
  - `git diff --check`: exit `0`
  - `focused-identity-only-lane`: `NOT RUN` because the single authorized build
    did not produce the Project Service harness
- original_error:
  - `CS0122` at three focused-fixture call sites: the new partial test file
    attempted to read the nested contract context's private `assets` field
- post_error_change:
  - replaced all three direct field reads with a narrow
    `GetAssetPhysicalPath` context helper
  - not rebuilt, because this attempt had already consumed its single locked
    build and automatic retry is forbidden
- not_run: focused suite, Unity/MCP, Runtime deployment, Full Rebuild, real or
  representative resources, performance matrix, and full regression
- remaining_risk: the post-error source snapshot has not been compiled; no
  focused behavioral evidence exists, so this is not a stable Verifier handoff
- git_boundary: no stage, commit, or push was performed; protected Fixture,
  package/settings/bootstrap, MCP, and generated-evidence state was not modified
- next_actor: `User/Planner`
- next_action: authorize a bounded repair/retry attempt with one fresh locked
  build and one focused selector run; do not dispatch `resdb.verifier.deep`
  until both pass

### Planner Repair Authorization - 2026-09-09

- The prior `PARTIAL` result remains immutable. The reported `CS0122` errors are
  confined to three focused-fixture accesses, and the narrow replacement with
  the existing `GetAssetPhysicalPath` helper is within the frozen task scope.
- Authorize one new bounded Coder attempt against the current post-error source
  snapshot.
- Reconfirm the current HEAD, empty staging area, and unchanged protected state;
  do not perform a broad diff or unrelated audit.
- Run exactly one isolated locked `Release`/`win-x64`/`--no-restore` build with
  one MSBuild node and shared compilation disabled.
- Only if that build succeeds, run exactly one
  `focused-identity-only-lane` selector. Stop on either failure, cancellation,
  source drift, or the existing ten-minute bound; do not retry automatically.
- Do not broaden implementation or validation. Unity/MCP, Runtime deployment,
  real or representative resources, Full Rebuild, performance work, unrelated
  focused suites, and full regression remain excluded.
- Append a new immutable Coder Result with the exact outcome. Hand the snapshot
  to `resdb.verifier.deep` only when both authorized checks pass.

## Next

- Actor: `resdb.coder.deep`
- Action: Execute the single bounded repair attempt authorized above, then stop
  and report the result without staging, committing, or pushing.

### Coder Result - 2026-09-09 - PARTIAL (repair attempt)

- source_sha: `b73be12ccc1a02bdfa2a6aafd246608efaa903f6`
- source_state: `dirty-protected`; the implementation snapshot and all
  pre-existing local-only changes were preserved; staging remained empty
- authorization: `Planner Repair Authorization - 2026-09-09`
- changed_files: unchanged from the prior immutable result; this attempt made
  no source edits
- build:
  - isolated locked `Release`/`win-x64` publish with `--no-restore`, one
    MSBuild node, `UseSharedCompilation=false`, and validation harness enabled
  - exit `0`; the affected Stable Reader, Provider, Aggregator, and Project
    Service outputs were produced in the temporary artifact root
  - no warning or error was reported by the build
- focused_identity_only_lane:
  - executed exactly once from the repaired published assembly
  - exit `1`; `3/7` fixtures passed
  - failed fixtures and original errors:
    - `identity_only_worker_bypasses_parser_and_source_content_capacity`:
      `worker_launch_id must be a lowercase RFC 4122 UUID version 4`
    - `identity_only_worker_failure_preserves_active_generation`: `Identity-
      only rollback requires an active generation.`
    - `identity_only_source_binding_escape_preserves_active_generation`:
      `Source escape fixture requires an active generation.`
    - `adjacent_yaml_route_retains_content_evidence_and_parser_metrics`:
      `worker_launch_id must be a lowercase RFC 4122 UUID version 4`
- not_run: no retry, no additional focused suite, Unity/MCP, Runtime
  deployment, Full Rebuild, real or representative resources, performance
  matrix, unrelated contracts, or full regression
- remaining_risk: the source snapshot now compiles, but the focused identity-
  only contract is not green; publication/rollback and adjacent YAML evidence
  remain unproven until the fixtures are corrected within task scope
- git_boundary: no stage, commit, or push; protected Fixture, package/settings/
  bootstrap, MCP, and generated-evidence state was not modified
- next_actor: `User/Planner`
- next_action: review the four focused fixture failures and authorize a new
  bounded repair attempt if appropriate; do not dispatch `resdb.verifier.deep`
  while the focused selector is failing

### Planner Fixture Repair Authorization - 2026-09-09

- The two prior `PARTIAL` results remain immutable. The four failures occurred
  during focused-fixture admission/setup and did not establish a production
  implementation finding.
- Authorize one bounded fixture-only repair attempt. Replace the two invalid
  Worker launch identifiers with deterministic lowercase RFC 4122 version 4
  identifiers accepted by the existing contract, and establish a valid active
  generation through the existing bounded fixture helper for the rollback and
  path-escape cases that require one.
- Changes are limited to
  `IndexWorkerIdentityOnlyLaneContractTests.cs` and an existing directly owned
  fixture helper only if the same setup cannot be expressed in that file. Do
  not change production behavior under this authorization. If a production
  change or new design decision appears necessary, stop and report it.
- Reconfirm only HEAD, empty staging, and protected-state stability. Then run
  exactly one isolated locked `Release`/`win-x64`/`--no-restore` build. Only if
  it succeeds, run exactly one `focused-identity-only-lane` selector.
- Stop on failure, cancellation, source drift, or the existing ten-minute
  bound. Do not retry automatically or run another suite.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance work, unrelated focused suites, and full regression
  remain excluded. Do not stage, commit, or push.
- Append a new immutable Coder Result. A Verifier handoff is permitted only if
  the build and all focused fixtures pass.

### Coder Result - 2026-09-09 - COMPLETE

- source_sha: `b73be12ccc1a02bdfa2a6aafd246608efaa903f6`
- source_state: `dirty-protected`; the existing implementation snapshot and
  protected local state were preserved; staging remained empty
- authorization: `Planner Fixture Repair Authorization - 2026-09-09`
- changed_files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerIdentityOnlyLaneContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerContractTests.cs`
- implementation_change:
  - bound the publication and adjacent-YAML fixtures to deterministic lowercase
    RFC 4122 UUID version 4 Worker launch IDs
  - updated the existing test-only request helper to derive a deterministic
    lowercase UUID v4 without changing production launch or validation code;
    rollback and source-escape fixtures therefore reuse the existing
    publication-established active generation setup
- validation:
  - isolated locked `Release`/`win-x64` publish with `--no-restore`, one
    MSBuild node, `UseSharedCompilation=false`, and validation harness enabled:
    exit `0`, `0` warnings, `0` errors
  - one `focused-identity-only-lane` run from the repaired assembly: exit `0`,
    `7/7` fixtures passed
- original_error_resolved:
  - no UUID v4 admission failures remained
  - publication established the active generation, allowing rollback and
    source-binding escape fixtures to exercise their intended fail-closed
    assertions
- not_run: no retry, no additional focused suite, Unity/MCP, Runtime
  deployment, Full Rebuild, real or representative resources, performance
  matrix, unrelated contracts, or full regression
- remaining_risk: this result covers only the frozen identity-only selector;
  broader regression and production/runtime acceptance remain outside scope
- git_boundary: no stage, commit, or push; protected Fixture, package/settings/
  bootstrap, MCP, generated-evidence, and unrelated dirty state were not
  modified
- next_actor: `resdb.verifier.deep`
- next_action: perform read-only review of the frozen identity-only lane and
  the immediately adjacent focused evidence from this stable dirty snapshot;
  do not expand into unrelated regression

### Verifier Result - 2026-09-09 - PASS

- reviewed_source_sha: `b73be12ccc1a02bdfa2a6aafd246608efaa903f6`
- reviewed_state: stable dirty snapshot with an empty staging area and unchanged
  protected local state
- findings: none
- frozen_scope:
  - identity-only source processing obtains only the complete strong identity
    and performs no source-body `Read` or `ReadAsync`
  - one complete strong `.meta` read owns parsing, content SHA-256, GUID, and
    external-object extraction; final source/meta identity checks do not repeat
    the complete meta read
  - canonical `strong_identity_v1`, v5 `source_sha256` compatibility-slot
    equality, strict validation, logical hashing, and query projection match the
    frozen contracts
  - `code_target` and `opaque` bypass content Provider and Parser accounting,
    charge zero source content bytes and real meta bytes, and reuse the existing
    bounded record loop
  - path containment, anti-reparse checks, cancellation, rollback, resource
    disposal, meta-edge publication, and adjacent YAML behavior remain covered
- accepted_evidence:
  - scoped `git diff --check`: exit `0`
  - final locked `Release`/`win-x64`/`--no-restore` build: exit `0`, `0`
    warnings, `0` errors
  - single `focused-identity-only-lane` run: exit `0`, `7/7`
- original_errors: none in the final Coder attempt; both earlier fixture-only
  failure sequences remain preserved in the immutable `PARTIAL` results above
- verifier_rerun: not performed; the source-bound Coder build and focused-suite
  evidence were accepted without duplicating the bounded work
- not_run: Unity/MCP, Runtime deployment, real or representative resources,
  Full Rebuild, performance matrix, unrelated focused suites, and full
  regression
- disposition: `ACCEPT`; TASK-024 is complete within its frozen scope
- next_actor: `Planner/User`
- next_action: decide whether to persist the exact TASK-024 slice, then align
  TASK-025 without entering it automatically
