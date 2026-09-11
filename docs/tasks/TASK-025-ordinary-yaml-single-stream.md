# TASK-025: Implement ordinary YAML single-stream processing

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-021`, `TASK-022`, `TASK-023`, `TASK-024`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice changes source/meta read ownership across the
  Stable Reader, ordinary YAML Provider, Index Worker, provisional Fact bridge,
  v4 routing boundary, v5 Evidence, and performance telemetry.

## Objective

Replace the production ordinary Unity YAML path's repeated complete reads with
one physical source pass and one physical `.meta` pass per attempt. The source
pass must concurrently own exact raw-content SHA-256, strict UTF-8 validation,
streaming Parser input, and final stable-source evidence. The `.meta` pass must
concurrently own parsing, exact raw-content SHA-256, GUID ownership, and
external-object references.

This is a bounded I/O-ownership correction. It preserves complete graph
semantics and fail-closed publication while leaving the admitted large-YAML v4
implementation, concurrency tuning, Source Epoch, and projection work to their
existing owners.

## Frozen Design

### Ordinary route definition

- The existing extension allowlist and Manifest classification remain
  authoritative. This task does not add, remove, or reclassify an extension.
- An ordinary YAML record is an accepted `yaml_candidate` whose exact existing
  v4 admission selects the ordinary route.
- A record admitted to the large-YAML v4 route remains owned by v4. TASK-025 may
  separate v4 admission from v4 execution only as required to select the route
  before an ordinary complete read; it must not change the admission decision,
  reason, receipt, profile, threshold, ticket, range plan, Parser behavior, or
  terminal result.
- A v4-admitted failure must not silently fall back to the ordinary Parser.

### One physical pass

- "Single stream" means one physical traversal of each source byte during one
  ordinary attempt, not merely one `FileStream` object or one logical API call.
- The source is opened once through a strong handle/path identity boundary.
  Every raw byte from offset zero through EOF is read from storage at most once.
- A bounded prefix needed for classification or v4 admission must be consumed
  from that same physical pass. If the route is ordinary, the buffered prefix
  is replayed from memory into hashing/decoding/Parser processing while the
  underlying source continues after the prefix. The implementation must not
  reopen, seek, or reread the prefix from storage.
- Do not materialize the complete source in a `byte[]`, `string`,
  `MemoryStream`, temporary file, or equivalent full-content buffer.
- The existing bounded streaming buffer model remains. A buffer may retain only
  the bounded routing prefix and normal parser/decoder working state.
- If the Parser completes before it has consumed EOF, the same open stream must
  be drained through the same hash and strict decoder before the attempt can
  complete. No Fact or Evidence may be finalized from a partial source pass.

### Ownership boundary

- The Index Worker owns orchestration, v4-versus-ordinary selection,
  provisional Fact lifecycle, capacity accounting, timeout translation,
  telemetry, and final publication eligibility.
- The Stable Reader owns reusable strong source/meta handle identity and final
  identity revalidation primitives. It must not perform a preliminary complete
  source hash for the ordinary route.
- The ordinary YAML Provider remains a streaming parser over a caller-owned
  `TextReader`. It must not open a physical path, own publication, or perform an
  independent source read.
- Keep dependency direction unchanged: the Provider must not depend on Project
  Service, and Stable Reader must not absorb Provider parsing behavior.

### Ordinary processing sequence

For each admitted ordinary YAML record, the route must:

1. Validate the Manifest record, logical path, resolved physical path,
   containment, anti-reparse boundary, and captured Manifest fingerprints.
2. Read `.meta` exactly once through a strong read. Reuse those exact bytes for
   strict meta parsing, complete raw SHA-256, GUID ownership, and all
   external-object reference extraction.
3. Open the source through one strong identity lease and verify the opened
   handle, current path, delete-pending state, and Manifest source identity.
4. Obtain any bounded v4-admission prefix from this session and make the exact
   existing route decision before starting an ordinary complete source pass.
5. For the ordinary decision, feed the buffered prefix plus the unread source
   remainder through one raw-byte hashing layer and one strict UTF-8 decoder
   into the existing YAML Provider Parser.
6. Preserve streaming FactBatch/backpressure behavior. Provider messages and
   Asset Identity remain provisional until EOF, content digest, source/meta
   identity, and terminal checks all succeed.
7. At EOF, finalize SHA-256 over the exact raw source bytes, including an
   accepted UTF-8 BOM when present. Decoding may remove the BOM for Parser input
   but hashing must not remove or normalize it.
8. Verify exact bytes read and logical length, compare the digest and length to
   the accepted Manifest fingerprint, and revalidate the original source handle
   against its current path without another content read.
9. Revalidate `.meta` strong identity against the identity captured by its
   single complete read, without reopening it for content hashing.
10. Only after every check succeeds, publish the deferred Provider completion
    and allow the complete candidate to proceed through existing validation and
    atomic generation publication.

### Encoding and Evidence

- Continue rejecting non-UTF-8 BOMs before semantic parsing.
- Use strict UTF-8 decoding with invalid byte sequences and incomplete terminal
  sequences rejected. Do not replace invalid bytes or normalize newlines.
- `source_evidence_kind` is exactly `content_sha256_v1`.
- `source_evidence_digest` and the structural `source_sha256` field both equal
  SHA-256 over the exact complete raw source byte sequence.
- `source_length` is the exact raw source length at the same stable identity.
- `.meta` SHA-256 remains separately owned and cannot substitute for source
  Evidence. Meta graph evidence remains complete.
- Do not change SQLite schema identity, `user_version`, v4 read-only query
  compatibility, or the first-v5 Full Rebuild migration boundary.

### Failure, retry, and cleanup

- Once any ordinary source or meta content byte has been consumed, the route
  must not automatically reopen and repeat a complete read in the same Worker
  attempt.
- A failure before any content byte is consumed may retain an existing bounded
  open/metadata retry only if it cannot duplicate content and does not weaken
  identity checks.
- Invalid UTF-8, non-UTF-8 BOM, incomplete/short read, source or meta identity
  drift, Manifest mismatch, path escape, replacement, deletion, I/O failure,
  non-scene timeout, Provider failure, cancellation, and publication uncertainty
  fail closed and preserve the previous active generation.
- Preserve the existing explicit Scene timeout contract: a `.unity`
  `file_timeout` may create only the existing zero-Fact `valid_degraded`
  candidate, and the default `require_complete` policy still prevents it from
  replacing the active generation. Do not broaden this exception to another
  extension or failure code.
- Failed or cancelled attempts must terminalize or discard provisional
  Provider Facts and Asset Identity so no partial graph becomes queryable.
- Dispose the source lease, meta read resources, decoder, hash owner, linked
  cancellation source, Parser-owned wrappers, and bounded buffers on every
  success, failure, exception, timeout, and cancellation path.

### Capacity and telemetry

- Continue to use the existing bounded Worker loop and existing
  `ParserConcurrency`. Do not add a scheduler, thread pool, Worker count,
  Parser count, or user concurrency setting.
- Ordinary YAML acquires the existing Parser accounting exactly once for the
  lifetime of its ordinary parse attempt.
- Content admission charges the logical source and meta sizes once because both
  are actually read. It must not double-charge the preliminary Stable Reader
  pass that this task removes.
- Keep the strict result-v3 performance schema and existing field names.
- A successful ordinary record contributes zero bytes to
  `stable_reader_source_read_bytes`, exactly one meta pass to
  `stable_reader_meta_read_bytes`, and exactly one complete source pass to
  `ordinary_provider_source_read_bytes`.
- `ordinary_provider_source_read_bytes` must equal the sum of exact ordinary
  source lengths for successful attempts, subject to truthful partial bytes for
  failed/cancelled attempts. It must not count prefix replay as a second
  physical read.
- Existing read duration, Provider execution, bridge publication, Parser
  concurrency, queue, backpressure, Aggregator, and heartbeat observations keep
  their current ownership and overlap rules. Do not sum overlapping durations
  into a new elapsed value or claim the product performance target.
- Update directly affected rebuild-measurement fixtures so the source-evidence
  and ordinary-YAML lanes report the new non-duplicated ownership truthfully,
  without changing the measurement schema or threshold policy.

## Scope

- Update the minimal Stable Reader strong lease/meta primitives needed for one
  ordinary source pass and final source/meta identity validation.
- Update the Project Service Index Worker ordinary-YAML orchestration, v4 route
  selection boundary, capacity accounting, provisional completion, cleanup, and
  result-v3 telemetry.
- Update the ordinary YAML Provider only if a small caller-owned stream contract
  change is required; retain its Parser and normalized Fact semantics.
- Preserve the admitted v4 execution path while making its pre-admission usable
  before the ordinary complete read.
- Update directly affected Worker and rebuild-measurement contract fixtures.
- Add one deterministic `focused-ordinary-yaml-single-stream` selector and its
  minimal dispatch.
- Append concise, sanitized Coder and Verifier results to this task card without
  overwriting prior entries.

## Constraints

- Preserve the exact extension allowlist, Manifest classification, v4 profile,
  admission and receipt semantics, complete graph output, normalized reference
  facts, FactBatch limits, backpressure, single SQLite Writer, candidate
  validation, recovery, and atomic immutable publication.
- Preserve TASK-024 identity-only behavior: `code_target` and `opaque` source
  bodies remain unread and must not enter the Parser.
- Do not redesign, expand, benchmark, or tune the large-YAML v4 implementation.
- Do not implement Source Epoch convergence, the Global Capacity Governor, the
  projection gate, extension UI, user settings, or a concurrency matrix.
- Do not change Parser/Worker counts, source-size thresholds, deadlines, retry
  thresholds, batching, transaction cadence, heartbeat cadence, result schema,
  database schema, or publication policy.
- Do not delete or broadly refactor existing Stable Reader or Provider harness
  paths that remain used by Forensic, v4, or focused compatibility fixtures.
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

- Optimizing identity-only, opaque, or admitted large-YAML v4 processing.
- Changing which resources are YAML candidates or which references are parsed.
- Adding another Parser implementation or buffering a complete YAML source.
- Changing v5 schema, graph semantics, timeout/degradation policy, or immutable
  generation compatibility.
- Source Epoch convergence, global cross-lane capacity, benchmark concurrency,
  projection, user controls, or the `<=600s` representative Full Rebuild claim.
- Unity, MCP, Runtime deployment, real-resource, large-resource, Full Rebuild,
  performance-matrix, or release acceptance.

## Acceptance Criteria

- [ ] An ordinary YAML fixture performs one physical source pass: each source
  byte is read from storage exactly once, the routing prefix is not reread, and
  no preliminary Stable Reader complete source read occurs.
- [ ] The same source pass supplies exact raw SHA-256, strict UTF-8 decoding,
  complete Parser input, and final `content_sha256_v1` Evidence without
  materializing the complete source.
- [ ] An accepted UTF-8 BOM is included in the raw digest but omitted from
  semantic Parser input; non-UTF-8 BOM, malformed UTF-8, and incomplete terminal
  sequences fail closed.
- [ ] `.meta` content is read exactly once and the same bytes own parsing,
  complete SHA-256, GUID validation, and external-object edge extraction; final
  meta validation performs no second content read.
- [ ] The final source digest and length equal the accepted Manifest fingerprint
  and v5 `source_evidence_digest`/`source_sha256`/`source_length`; mismatches do
  not publish.
- [ ] Source/meta drift, short read, path escape, replacement, cancellation,
  I/O or Provider failure, and non-scene timeout release all resources, discard
  provisional output, and preserve the previous active generation.
- [ ] Existing `.unity` timeout degradation remains limited to
  `file_timeout`, zero committed Facts, and existing publication-policy gates;
  no new degraded outcome is introduced.
- [ ] Exact existing v4 admission decisions and receipts remain stable. A
  v4-admitted record uses v4 without ordinary fallback, while a non-admitted
  record continues from its already-open single source session.
- [ ] Successful ordinary telemetry records Stable Reader source bytes as zero,
  meta bytes once, ordinary Provider source bytes exactly once, and one Parser
  attempt without double charging or relabelling overlapping duration.
- [ ] Identity-only/opaque fixtures retain zero source-body reads and zero
  Parser use; an adjacent admitted-v4 fixture retains its existing route,
  receipt, Facts, and terminal behavior.
- [ ] The affected locked Release build and exactly one
  `focused-ordinary-yaml-single-stream` suite pass without warning or error.

## Verification

- Build the affected validation harness in `Release` for `win-x64` with the
  locked toolchain, `--no-restore`, isolated artifacts, one MSBuild node, and
  shared compilation disabled.
- Run exactly one deterministic `focused-ordinary-yaml-single-stream` suite.
- Use bounded generated source/meta fixtures and direct open/read/identity
  probes. Do not inspect a real project or allocate a large payload.
- The selector must cover normal references and meta edges; prefix ownership;
  raw digest/BOM/strict UTF-8; early Parser completion and EOF drain; exact
  telemetry/capacity; source/meta drift and cleanup; timeout/degradation; and
  adjacent identity-only and admitted-v4 route preservation.
- Expected duration: `<= 10 minutes`; stop and notify the User if the bound is
  reached. Do not retry automatically.
- Do not run an additional focused suite or full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
and remaining-risk results here.

### Coder Result - 2026-09-09

- Status: `PARTIAL`. The frozen implementation is present, but the one allowed
  source-bound build failed. The build was not retried and the focused suite
  was not started.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The current
  implementation/test snapshot is bound by
  `sha256:7b6bc1ea88478020a8acaa4db5595438cf0d835c143ad8857c5ee81e05b5f9c9`
  over the sorted relative-path and per-file SHA-256 tuples below.
- Changed implementation files:
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/LockedSourceTextSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/StableReaderModels.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerDocumentRangeV4.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
- Changed focused-test files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerIdentityOnlyLaneContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`
- Implementation summary: ordinary YAML now captures the routing prefix and
  consumes the remaining source through one locked hashing/strict-decoding
  session; the prefix is replayed only in memory. The same session is drained
  and identity-validated before final Asset Identity and Provider terminal
  publication. Meta content is captured once and retained under a strong
  identity lease. Provisional structured identity messages prevent partial
  Identity or Facts from making a candidate publishable. Existing v4 admission can
  consume a supplied prefix without ordinary fallback. Directly affected read
  ownership assertions and one six-fixture focused selector were added.
- Build command: pinned SDK `10.0.300`; Project Service validation Harness
  `Release`, `win-x64`, `--no-restore`, `--no-incremental`, one MSBuild node,
  shared compilation disabled, with Project Service, Stable Reader, Provider,
  and Aggregator outputs and package cache under one isolated temporary project
  root. Exit `1`, warnings `0`, errors `5`, elapsed `13.25s`.
- Original build errors:
  - `IndexWorkerDocumentRangeV4.cs(245,47)`: `CS1002`, `; expected`.
  - `IndexWorkerDocumentRangeV4.cs(245,47)`: `CS1513`, `} expected`.
  - `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs(138,30)`,
    `(139,26)`, and `(140,20)`: `CS1001`, `Identifier expected`.
- Post-failure correction: the extra v4 admission-call parenthesis and three
  missing `string` constant types were corrected locally. A separate
  provisional-message naming mismatch found before the build was also made
  consistent. Per the one-build/no-retry gate, these corrections have only
  static evidence and were not compiled in this attempt.
- Post-correction focused static checks: `git diff --check` exit `0` with only
  pre-existing line-ending notices; targeted negative scan for the four known
  syntax/name patterns found `0` matches; staging remained empty. The
  `MetaFirstCoordinator.cs` working-tree notice has no effective content diff
  and is not part of this result.
- `NOT RUN`: `focused-ordinary-yaml-single-stream`, any additional build or
  suite, full contracts/regression, Unity or Unity MCP, Runtime deployment,
  Full Rebuild, real/large-resource reads, external-project validation, and
  performance measurement.
- Protected state: existing local-only Fixture, MCP, package/settings,
  bootstrap, generated-evidence, historical task-card, and unrelated dirty
  state was not modified, cleaned, staged, committed, or pushed. No protected
  `Library/ResDB` tree was scanned or cleaned.
- Remaining risk: the corrected snapshot has no compiler or execution evidence.
  All six focused fixtures and the integration semantics they cover remain
  unverified until a separately authorized validation attempt succeeds.
- Completed: frozen code/test implementation, one bounded source-bound build
  attempt, error preservation, local syntax corrections, and immutable
  `PARTIAL` handoff.
- Next actor: `User` or `Planner`.
- Next action: decide whether to authorize one new bounded validation attempt
  from this corrected snapshot. Do not hand the snapshot to Verifier until the
  locked build and the single focused selector both pass.

### Planner Repair Authorization - 2026-09-09

- The prior `PARTIAL` Result remains immutable. Its five compiler errors were
  syntax/fixture declaration issues, and the reported corrections are within
  the frozen TASK-025 implementation and focused-test scope.
- Authorize one new bounded validation attempt against the current corrected
  snapshot. Recompute the source snapshot identity before running checks; do
  not rely on the previous hash if any file changed.
- Run exactly one isolated locked `Release`/`win-x64` build with `--no-restore`,
  `--no-incremental`, one MSBuild node, shared compilation disabled, and the
  existing isolated artifacts/package cache. Only if it succeeds, run exactly
  one `focused-ordinary-yaml-single-stream` selector from that build.
- Stop on any build or selector failure, cancellation, source drift, or the
  existing ten-minute bound. Do not retry automatically, run another suite, or
  broaden the implementation. A new compiler error is not permission for an
  unbounded repair loop; append a new immutable `PARTIAL` Result instead.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- Hand the snapshot to `resdb.verifier.deep` only if the build and the single
  focused selector both pass.

### Coder Bounded Validation Result - 2026-09-09 Attempt 2

- Status: `PARTIAL`. The one newly authorized build failed, so validation
  stopped immediately. No repair, retry, or focused selector was started.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The 11-file
  implementation/test snapshot SHA-256 was recomputed before and after the
  build and remained
  `7b6bc1ea88478020a8acaa4db5595438cf0d835c143ad8857c5ee81e05b5f9c9`;
  no source drift was observed.
- Build command: pinned SDK `10.0.300`; Project Service validation Harness
  `Release`, `win-x64`, `--no-restore`, `--no-incremental`, one MSBuild node,
  shared compilation disabled, with Project Service, Stable Reader, Provider,
  and Aggregator outputs and package cache under the existing isolated
  temporary project root. Exit `1`, warnings `0`, errors `1`, elapsed `15.72s`.
- Original error:
  `IndexWorkerRuntime.cs(1619,41): error CS8602: Dereference of a possibly null
  reference.` The expression dereferences `record.SourceFingerprint` after an
  earlier null-forgiving use; no source change was made under this validation-
  only authorization.
- Post-failure checks: the source snapshot identity remained unchanged;
  `git diff --check` exited `0` with only pre-existing line-ending notices;
  HEAD remained unchanged and staging remained empty.
- `NOT RUN`: `focused-ordinary-yaml-single-stream`, any additional build or
  suite, full contracts/regression, Unity or Unity MCP, Runtime deployment,
  Full Rebuild, real/representative/large-resource reads, external-project
  validation, and performance measurement.
- Protected state: existing local-only Fixture, MCP, package/settings,
  bootstrap, generated-evidence, historical task-card, and unrelated dirty
  state was not modified, cleaned, staged, committed, or pushed. No protected
  `Library/ResDB` tree was scanned or cleaned.
- Remaining risk: the implementation still has no successful compilation or
  execution evidence. The six focused fixtures and their integration semantics
  remain unverified.
- Completed: one authorized bounded source-bound build attempt, source-drift
  check, original-error preservation, and immutable `PARTIAL` handoff.
- Next actor: `User` or `Planner`.
- Next action: decide whether to authorize a narrow nullable-flow correction
  and a separate bounded validation attempt. Do not dispatch
  `resdb.verifier.deep` until both the locked build and the single focused
  selector pass.

### Planner Nullable-Flow Repair Authorization - 2026-09-09

- Both prior `PARTIAL` Results remain immutable. Attempt 2 established one
  source-stable compiler finding only: nullable flow was not retained across
  repeated access to the already required `SourceFingerprint`.
- Authorize one narrow runtime-source correction at the reported validation
  block in `IndexWorkerRuntime.cs`: bind the already validated non-null source
  fingerprint once, or apply an equivalent nullable-flow-only correction. The
  change must not alter validation order, failure codes, digest/length checks,
  stream ownership, telemetry, or runtime behavior.
- No other production or fixture edit is authorized by this correction. If the
  compiler requires a broader semantic change, stop and report it.
- After the correction, recompute the complete TASK-025 source snapshot
  identity and run exactly one isolated locked `Release`/`win-x64` build with
  `--no-restore`, `--no-incremental`, one MSBuild node, shared compilation
  disabled, and the existing isolated artifacts/package cache.
- Only if the build succeeds, run exactly one
  `focused-ordinary-yaml-single-stream` selector. Stop on any failure,
  cancellation, source drift, or the existing ten-minute bound; do not retry
  automatically or run another suite.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- Append a new immutable Coder Result. Hand the stable snapshot to
  `resdb.verifier.deep` only if both authorized checks pass.

### Coder Nullable-Flow Repair Result - 2026-09-09 Attempt 3

- Status: `COMPLETE` for the authorized nullable-flow correction and bounded
  validation. Both required checks passed without retry or scope expansion.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot SHA-256 was recomputed after
  the repair, after the build, and after the focused selector; it remained
  `547fd307df05936b6ee5fe726cb60c209e41f0d649fdaa6a410348a89b9a0571`.
- Authorized source correction: only
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  changed. The existing validation block now binds the already required
  non-null `SourceFingerprint` once after meta-lease validation and reuses that
  reference for the unchanged source fingerprint check and two length
  comparisons. Validation order, branches, failure codes, stream ownership,
  telemetry, and runtime behavior are unchanged.
- Build: pinned SDK `10.0.300`; Project Service validation Harness `Release`,
  `win-x64`, `--no-restore`, `--no-incremental`, one MSBuild node, shared
  compilation disabled, with all nested outputs and package cache under the
  existing isolated temporary project root. Exit `0`, warnings `0`, errors
  `0`, elapsed `17.49s`.
- Focused validation: one execution of
  `focused-ordinary-yaml-single-stream` from the source-bound build, using the
  isolated minimal project root. Exit `0`, fixtures `6/6`, elapsed about
  `3.19s`.
- Final checks: source identity unchanged; `git diff --check` exit `0` with
  only pre-existing line-ending notices; HEAD unchanged and staging empty.
- Original errors: none in this attempt. The immutable Attempt 1 and Attempt 2
  Results retain their prior compiler errors and dispositions.
- `NOT RUN`: any additional build or selector, other focused suites, full
  contracts/regression, Unity or Unity MCP, Runtime deployment, Full Rebuild,
  real/representative/large-resource reads, external-project validation, and
  performance measurement.
- Protected state: existing local-only Fixture, MCP, package/settings,
  bootstrap, generated-evidence, historical task-card, and unrelated dirty
  state was not modified, cleaned, staged, committed, or pushed. No protected
  `Library/ResDB` tree was scanned or cleaned.
- Remaining risk: validation is intentionally limited to the affected locked
  build and six deterministic focused fixtures. Full regression, Unity,
  deployment, representative data, and performance acceptance remain outside
  TASK-025 Coder evidence.
- Completed: the narrow nullable-flow correction, source-stable locked build,
  source-stable focused selector, and immutable Coder handoff.
- Next actor: `User`.
- Next action: dispatch `resdb.verifier.deep` to review the frozen TASK-025
  implementation and the source-bound build/focused evidence. Coder must not
  start further checks or changes without a new decision.

### Planner Finding Repair Authorization - 2026-09-10

- The frozen Verifier review returned `FAIL`. Preserve that conclusion and all
  prior Coder Results as immutable history. This authorization is limited to
  the two reported findings and their immediately adjacent deterministic
  fixtures; it does not reopen the TASK-025 design or permit unrelated
  refactoring.
- `P1` - complete the ordinary-YAML file-level deadline boundary:
  - For a non-Scene YAML record, the existing file-level deadline must cover
    Provider execution, EOF drain, final source/meta identity validation, and
    identity finalization. A deadline reached anywhere in that sequence must
    fail closed and must never publish `FileCompleted`.
  - For a Scene, reaching the deadline must stop Parser work and discard or
    roll back every provisional Fact from that attempt. To preserve the frozen
    zero-Fact `valid_degraded` outcome with complete `content_sha256_v1`, the
    implementation may continue a sequential drain of the same already-open
    source stream under the Worker cancellation token only.
  - A completed drain after the Scene deadline must still terminate as
    `file_timeout` / `valid_degraded`; it must not convert the attempt to
    `FileCompleted`. Worker cancellation must stop the drain immediately.
    The default `require_complete` publication rule remains unchanged and must
    continue to reject a degraded candidate as an active-generation
    replacement.
- `P2` - source-bind the v4 admission prefix and ticket:
  - Bind the prefix captured during v4 admission to the strong source and meta
    identity observed by that admission.
  - When v4 execution reopens source and meta, validate both strong identities
    against the admission identity before reusing the supplied prefix or
    ticket. Any mismatch must fail closed without a second admission attempt
    and without ordinary-route fallback.
  - Add a deterministic replacement/drift fixture in which source content is
    changed while length and the existing weak Manifest fingerprint are
    preserved. The fixture must prove that the stale supplied prefix/ticket is
    rejected.
- Keep stream ownership, bounded-prefix limits, single-pass ordinary parsing,
  v4 routing decisions, Fact aggregation semantics, telemetry contracts, and
  unrelated failure codes unchanged except where the two findings explicitly
  require different terminal handling.
- Recompute and record the complete TASK-025 source snapshot identity after
  the repair. Run exactly one isolated locked `Release`/`win-x64` build using
  the established source-bound options. Only if that build succeeds, run
  exactly one `focused-ordinary-yaml-single-stream` selector from the same
  build.
- Stop on the first build or selector failure, cancellation, source drift, or
  the existing ten-minute bound. Append a new immutable `PARTIAL` Result and
  do not repair-and-retry within the same authorization.
- Unity/MCP, Runtime deployment, real or representative resource reads, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- On success, append an immutable Coder Result and hand the stable snapshot to
  `resdb.verifier.deep`. The repair recheck must examine only the original
  `P1`/`P2` findings and their immediately adjacent regression surface.

## Next

- Actor: `resdb.coder.deep`
- Action: Diagnose and repair the single remaining Scene-timeout P1 failure
  authorized below, execute the fresh bounded build and focused validation
  once, append an immutable Coder Result, and stop without staging or
  committing.

### Coder Finding Repair Result - 2026-09-10 Attempt 4

- Status: `PARTIAL`. The two authorized findings were implemented in the
  working snapshot, but the single permitted locked build failed in focused
  fixture code. Per the validation gate, no correction, build retry, or
  selector execution was attempted.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot remained
  `sha256:d14d6817cb334d33e64fd60220f55de3101425a4f6293c72684241f1fbbbe87d`
  before and after the build. The digest is over sorted relative-path, tab,
  per-file SHA-256 tuples encoded as UTF-8 with LF terminators.
- Changed files in this repair:
  - `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/LockedSourceTextSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerDocumentRangeV4.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`
- Implemented `P1`: ordinary Provider completion is deferred through the
  file-token-protected drain, strong source/meta validation, identity
  finalization, and terminal publication. Local Scene timeout resumes only the
  same open stream under the Worker token, then records `file_timeout`; local
  non-Scene timeout records failure and remains fail closed. A cancelled drain
  observation no longer poisons the open session, while Worker cancellation
  still stops subsequent drain work. Focused fixtures cover provisional-Fact
  rollback, post-Provider non-Scene timeout, drain cancellation/resumption,
  and the unchanged default `require_complete` rejection.
- Implemented `P2`: pre-admission now produces an immutable handoff containing
  the prefix, admission receipt/ticket, and strong source/meta identities.
  Production v4 execution validates both reopened identities before consuming
  that handoff and performs no second admission in the bound path. A same-size,
  same-mtime source replacement fixture expects `index_worker_v4_route_drift`
  with no ordinary fallback or planning.
- Static check: `git diff --check`, exit `0`; only pre-existing line-ending
  notices were emitted. Isolated locked assets were present `5/5`; staging
  remained empty.
- Build: pinned SDK `10.0.300`; Project Service validation Harness `Release`,
  `win-x64`, `--no-restore`, `--no-incremental`, one MSBuild node, shared
  compilation disabled, with all nested outputs and package cache under the
  established isolated project root. Exit `1`, warnings `0`, errors `2`,
  elapsed `16.74s`.
- Original errors:
  - `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs(399,20): error CS7036`:
    the new seed call omitted the required `limits` argument for
    `IndexWorkerContractContext.CreateRequest(...)`.
  - `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs(448,20): error CS7036`:
    the second new seed call omitted the same required `limits` argument.
- `NOT RUN`: `focused-ordinary-yaml-single-stream` because its build gate
  failed; any additional build or selector; other focused suites; full
  contracts/regression; Unity or Unity MCP; Runtime deployment; Full Rebuild;
  real, representative, large-resource, or external-project validation; and
  performance measurement.
- Protected state: existing local configuration, package/settings/bootstrap,
  and generated evidence remained unmodified, unstaged, and uncleared. No Git
  add, commit, push, reset, or clean was run.
- Remaining risk: the repair snapshot has not compiled or executed. The two
  reported fixture call-site errors are the first blocking evidence; no claim
  is made about later compiler or runtime findings.
- Next handoff: actor `User/Planner`; action authorize or defer a new narrow
  compile-only correction for the two reported fixture calls; gate a fresh
  immutable attempt before any Verifier review. `resdb.verifier.deep` was not
  notified because no stable build-backed snapshot exists.

### Planner Fixture Call-Site Repair Authorization - 2026-09-10

- Preserve Attempt 4 and the subsequent Verifier read-only triage as immutable
  `PARTIAL` evidence. No formal repair verdict exists because the build gate
  failed before the focused selector could run.
- Authorize edits only to the two newly added
  `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`
  `IndexWorkerContractContext.CreateRequest(...)` call sites reported as
  `CS7036`. Supply the required `limits` argument using the same established
  deterministic test-limit construction as the adjacent focused fixtures.
- This is a fixture compile correction only. Do not modify production code,
  deadline behavior, v4 identity binding, terminal semantics, failure codes,
  telemetry, or any other fixture behavior. If satisfying the compiler requires
  a broader or semantic change, stop and append a new immutable `PARTIAL`
  Result.
- Recompute and record the complete TASK-025 source snapshot identity after
  the correction. Run exactly one isolated locked `Release`/`win-x64` build
  with the established source-bound options.
- Only if that build succeeds, run exactly one
  `focused-ordinary-yaml-single-stream` selector from the same build. Stop on
  the first failure, cancellation, source drift, or the existing ten-minute
  bound; do not repair-and-retry under this authorization.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- Append a new immutable Coder Result. If both authorized checks pass, hand
  the stable snapshot to `resdb.verifier.deep` for a repair recheck limited to
  the original `P1`/`P2` findings and their immediately adjacent regression
  surface.

### Coder Fixture Call-Site Repair Result - 2026-09-10 Attempt 5

- Status: `PARTIAL`. The two authorized fixture call sites were corrected and
  the single locked build passed, but the single focused selector failed. Per
  the validation gate, no source correction, build retry, or selector retry
  was attempted.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot remained
  `sha256:44efc202b0f943c3eed28e1407c873ce7aeb34c81dcc6b08e6a64d686262602a`
  before and after validation. The digest is over sorted relative-path, tab,
  per-file SHA-256 tuples encoded as UTF-8 with LF terminators.
- Authorized change: only the two reported calls in
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`
  changed. Each seed request now supplies its fixture context's established
  `worker.DefaultLimits()` value. No production source, deadline behavior, v4
  identity binding, terminal semantics, failure code, telemetry, or other
  fixture behavior changed in this attempt.
- Pre-validation checks: the pre-repair snapshot exactly matched Attempt 4
  `sha256:d14d6817cb334d33e64fd60220f55de3101425a4f6293c72684241f1fbbbe87d`;
  both corrected call sites were inspected; `git diff --check` exited `0`
  with only pre-existing line-ending notices; staging was empty.
- Build: pinned SDK `10.0.300`; Project Service validation Harness `Release`,
  `win-x64`, `--no-restore`, `--no-incremental`, one MSBuild node, shared
  compilation disabled, with all nested outputs and package cache under the
  established isolated project root. Exit `0`, warnings `0`, errors `0`,
  elapsed `17.72s`.
- Focused validation: exactly one execution of
  `focused-ordinary-yaml-single-stream` from that build. Run id
  `20260910T042729730Z`; exit `1`; fixtures `6/9`; elapsed `6.28s`.
- Original focused errors:
  - `ordinary_scene_timeout_drains_and_finalizes_before_degradation` failed at
    `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs:361` with
    `System.InvalidOperationException: Sequence contains no matching element`
    while selecting the expected attempt.
  - `ordinary_non_scene_finalization_timeout_fails_closed` failed at line 425
    with `System.InvalidOperationException: A non-Scene deadline reached after
    Provider execution published FileCompleted.`
  - `ordinary_scene_timeout_respects_require_complete` failed at line 482 with
    `System.InvalidOperationException: The default require_complete rule
    published a degraded Scene candidate.`
- `NOT RUN`: any additional build or focused selector; other focused suites;
  full contracts/regression; Unity or Unity MCP; Runtime deployment; Full
  Rebuild; real, representative, large-resource, or external-project
  validation; and performance measurement.
- Protected state: existing local configuration, package/settings/bootstrap,
  and generated evidence remained unmodified, unstaged, and uncleared. No Git
  add, commit, push, reset, or clean was run.
- Remaining risk: the repair now compiles, but the original `P1` deadline
  repair and its adjacent assertions are not validated; the three first-run
  failures above require bounded diagnosis under a new authorization. No
  conclusion is drawn about `P2` beyond the six focused fixtures that passed.
- Next handoff: actor `User/Planner`; action review the three first-run focused
  failures and authorize or defer a bounded semantic repair attempt; gate a
  fresh immutable attempt before Verifier review. `resdb.verifier.deep` was
  not notified because both required checks did not pass.

### Planner Focused P1 Semantic Repair Authorization - 2026-09-10

- Preserve Attempt 5 and its three original focused failures as immutable
  `PARTIAL` evidence. This authorization is limited to diagnosing and
  correcting those failures; it does not reopen the v4 `P2` design or permit
  unrelated refactoring.
- Establish the cause of each first-run failure before changing its assertion:
  - A Scene deadline must leave an observable terminal attempt with
    `file_timeout`, zero committed provisional Facts, and the frozen zero-Fact
    `valid_degraded` outcome only after same-stream drain and final identity
    evidence complete. Correct the implementation or the fixture's attempt
    selection only according to that contract; do not hide a missing attempt
    by weakening the assertion.
  - A non-Scene deadline reached after Provider execution but before final
    drain/identity completion must fail closed, publish no `FileCompleted`,
    and commit no provisional Facts.
  - Under the default `require_complete` rule, a degraded Scene candidate must
    not publish or replace the active generation. Existing active state must
    remain unchanged.
- Worker cancellation must still stop any post-timeout drain immediately. The
  already implemented v4 admission source/meta identity binding, no-readmit
  rule, and no-ordinary-fallback rule must remain unchanged.
- Limit edits to the P1 deadline/finalization path and its immediately adjacent
  deterministic fixtures or fixture helpers. Do not change public schemas,
  unrelated failure codes, telemetry meaning, routing thresholds, concurrency,
  Stable Reader ownership, or Aggregator behavior. If a broader change is
  required, stop and append a new immutable `PARTIAL` Result.
- Recompute and record the complete TASK-025 source snapshot identity after
  the repair. Run exactly one isolated locked `Release`/`win-x64` build using
  the established source-bound options.
- Only if that build succeeds, run exactly one
  `focused-ordinary-yaml-single-stream` selector from the same build. The
  acceptance target is `9/9`, including all previously passing `P2` fixtures.
  Stop on the first failure, cancellation, source drift, or the existing
  ten-minute bound; do not repair-and-retry under this authorization.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- Append a new immutable Coder Result. If both checks pass, hand the stable
  snapshot to `resdb.verifier.deep` for a repair recheck limited to the
  original `P1`/`P2` findings and this adjacent regression surface.

### Coder Focused P1 Semantic Repair Result - 2026-09-10 Attempt 6

- Status: `PARTIAL`. The three Attempt 5 failures were diagnosed and the
  adjacent deterministic fixtures were corrected, but the single permitted
  focused selector finished `8/9`. Validation stopped at that failure; no
  source correction, build retry, or selector retry was attempted.
- Diagnosis: each of the three failing jobs from Attempt 5 terminated as
  `unity_yaml_yaml_syntax_error` before reaching the intended post-Provider
  deadline seam. Their newly added source fixtures lacked the required Unity
  YAML `%YAML 1.1` and `%TAG !u!` envelope. This was a fixture-input defect,
  not evidence that those three deadline branches had executed.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot was recomputed before and
  after validation and remained
  `sha256:90b0910264c76eb21c248cab72a6d799d5dc82c69279e7e8db955fa51763485a`.
  The digest is over sorted relative-path, tab, per-file SHA-256 tuples encoded
  as UTF-8 with LF terminators.
- Changed file in this attempt:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`.
  The Scene timeout, non-Scene finalization-timeout, and default
  `require_complete` fixtures now use valid Unity YAML envelopes. Their
  assertions were not weakened. No production source or `P2` path changed in
  this attempt.
- Pre-validation checks: pinned SDK `10.0.300`; isolated project root and five
  locked `project.assets.json` files present; `git diff --check` exited `0`
  with only pre-existing line-ending notices; staging remained empty.
- Build: Project Service validation Harness `Release`, `win-x64`,
  `--no-restore`, `--no-incremental`, one MSBuild node, shared compilation
  disabled, with nested outputs and package cache under the established
  isolated project root. Exactly one execution; exit `0`, warnings `0`, errors
  `0`, elapsed `15.97s`.
- Focused validation: exactly one execution of
  `focused-ordinary-yaml-single-stream` from that build. Run id
  `20260910T060902393Z`; exit `1`; fixtures `8/9`; elapsed `6.35s`. The
  non-Scene post-Provider deadline case, default `require_complete` case, and
  previously passing `P2` fixtures passed.
- Original focused error:
  `ordinary_scene_timeout_drains_and_finalizes_before_degradation` failed at
  `IndexWorkerOrdinaryYamlSingleStreamContractTests.cs:365` with
  `System.InvalidOperationException: Scene timeout did not drain and finalize
  the same source pass before degradation.`
- `NOT RUN`: any additional build or focused selector; further failure
  diagnosis; other focused suites; full contracts/regression; Unity or Unity
  MCP; Runtime deployment; Full Rebuild; real, representative, large-resource,
  or external-project validation; and performance measurement.
- Protected state: existing local configuration, package/settings/bootstrap,
  and generated evidence remained unmodified, unstaged, and uncleared. No Git
  add, commit, push, reset, or clean was run.
- Remaining risk: the Scene deadline path now reaches its intended fixture but
  fails at least one member of the compound terminal/evidence assertion. The
  exact mismatching member is intentionally not diagnosed after the authorized
  first failure. Therefore the original Scene portion of `P1` remains open;
  no Verifier handoff is made from this partial snapshot.
- Next handoff: actor `User/Planner`; action review this first-run failure and
  authorize or defer a new narrowly bounded diagnosis/repair attempt. Gate any
  further Coder work before `resdb.verifier.deep` rechecks the original
  findings.

### Planner Scene Timeout Closure Authorization - 2026-09-10

- Preserve Attempt 6 and its original `8/9` result as immutable `PARTIAL`
  evidence. Freeze the now-passing non-Scene deadline case, default
  `require_complete` case, and all previously passing `P2` fixtures; do not
  redesign or weaken them.
- Diagnose the exact failed member of
  `ordinary_scene_timeout_drains_and_finalizes_before_degradation`. The
  fixture may split its compound assertion into field-specific assertions or
  add concise deterministic diagnostics so the terminal attempt, source drain,
  identity evidence, zero-Fact rollback, failure code, and degraded outcome
  can be distinguished. Do not weaken any expected value merely to pass.
- Correct only the responsible Scene-timeout same-stream drain/finalization
  path or its immediately adjacent fixture/helper. The required terminal
  semantics remain:
  - Parser work stops at the file deadline and all provisional Facts are
    discarded or rolled back.
  - The same already-open source stream may drain only under the Worker token;
    Worker cancellation stops that drain immediately.
  - A completed drain must finalize complete source/meta identity evidence and
    terminate as `file_timeout` with zero-Fact `valid_degraded`; it must never
    publish `FileCompleted`.
  - The default `require_complete` rule must continue to reject that degraded
    candidate without replacing existing active state.
- Do not alter public schemas, v4 admission identity binding, no-readmit or
  no-fallback rules, non-Scene behavior, unrelated failure codes, telemetry
  meaning, routing thresholds, concurrency, Stable Reader ownership, or
  Aggregator behavior. If closure requires a broader semantic change, stop and
  append a new immutable `PARTIAL` Result.
- Recompute and record the complete TASK-025 source snapshot identity after
  the repair. Run exactly one isolated locked `Release`/`win-x64` build using
  the established source-bound options.
- Only if that build succeeds, run exactly one
  `focused-ordinary-yaml-single-stream` selector from the same build. The
  acceptance target is `9/9`. Stop on the first failure, cancellation, source
  drift, or the existing ten-minute bound; do not repair-and-retry under this
  authorization.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, unrelated focused suites, and full
  regression remain excluded. Do not stage, commit, or push.
- Append a new immutable Coder Result. If both checks pass, hand the stable
  snapshot to `resdb.verifier.deep` for a repair recheck limited to the
  original `P1`/`P2` findings and their immediately adjacent regression
  surface.

### Coder Scene Timeout Closure Result - 2026-09-10 Attempt 7

- Status: `PARTIAL`. The remaining Scene assertion was diagnosed and the
  adjacent fixture was corrected, but the single permitted locked build failed
  because a pinned dependency payload was absent from the isolated package
  cache. Validation stopped immediately; no restore, repair, build retry, or
  focused selector was attempted.
- Exact failed assertion member from Attempt 6:
  `attempt.ProvisionalFactCount` expected `1` and was `0`. All other members of
  that compound assertion matched: the result and database were
  `valid_degraded`; the attempt was `cancelled/file_timeout`; committed and
  database-resident provisional Facts and queryable evidence were zero; source
  bytes, source digest/length, meta bytes, and read ownership were complete.
- Root cause of the field mismatch: the observed ordinary Provider execution
  took about `42.7 ms`, while the fixture's file deadline was only `25 ms`.
  The Parser therefore reached the deadline before the fixture's reference was
  emitted, rather than at the intended post-Provider delay seam.
- Changed file in this attempt:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerOrdinaryYamlSingleStreamContractTests.cs`.
  Only the Scene timeout fixture changed. It now gives the small Parser a
  `500 ms` file deadline and uses a `750 ms` post-Provider synthetic delay, so
  the existing expected provisional Fact is emitted before the deterministic
  timeout and must still be rolled back. The original expected values were not
  weakened. The compound assertion was split into terminal, attempt, Fact
  rollback, identity, and read-ownership checks with concise field values.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot was recomputed before and
  after the build and remained
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
  The digest is over sorted relative-path, tab, per-file SHA-256 tuples encoded
  as UTF-8 with LF terminators.
- Pre-validation checks: pinned SDK `10.0.300`; five locked
  `project.assets.json` files present; `git diff --check` exited `0` with only
  pre-existing line-ending notices; staging remained empty.
- Build: Project Service validation Harness `Release`, `win-x64`,
  `--no-restore`, `--no-incremental`, one MSBuild node, shared compilation
  disabled, using the established isolated artifacts and package root. Exactly
  one execution; exit `1`, warnings `2`, errors `16`, elapsed `5.26s`.
- Original build failure: MSBuild reported `MSB3106` because pinned
  `YamlDotNet 18.1.0` had no `lib/net10.0/YamlDotNet.dll` payload in the
  isolated package cache. Stable Reader compilation then reported repeated
  `CS0246` errors for `YamlDotNet`, `Scalar`, `NodeEvent`, `IParser`, and
  `ParsingEvent`. A direct read-only existence check confirmed that the
  referenced DLL was absent. No lock file or package configuration changed.
- `NOT RUN`: `focused-ordinary-yaml-single-stream` because its build gate
  failed; any additional build, restore, or focused selector; other focused
  suites; full contracts/regression; Unity or Unity MCP; Runtime deployment;
  Full Rebuild; real, representative, large-resource, or external-project
  validation; and performance measurement.
- Protected state: existing local configuration, package/settings/bootstrap,
  and generated evidence remained unmodified, unstaged, and uncleared. No Git
  add, commit, push, reset, or clean was run.
- Remaining risk: the fixture correction has no compiler or execution evidence
  under this attempt, so the Scene portion of `P1` remains open. The passing
  non-Scene, default `require_complete`, and `P2` evidence from Attempt 6 was
  not rerun or modified.
- Next handoff: actor `User/Planner`; action decide whether to authorize one
  pinned, lock-file-preserving restore or provide an intact isolated cache,
  followed by one fresh source-bound build and focused selector. Do not hand
  this partial snapshot to `resdb.verifier.deep` yet.

### Planner Shared-Cache Validation Continuation Authorization - 2026-09-10

- Preserve Attempt 7 and its original dependency-payload build failure as
  immutable `PARTIAL` evidence. The Scene-timeout fixture correction already
  present in source is the only TASK-025 change under review; this continuation
  does not authorize another implementation or fixture edit.
- TASK-026 is accepted and `DONE`. Use its validation-workspace resolver and
  shared reusable cache for this continuation. Do not return to an
  operating-system temporary root, clone the package cache into the run, or
  reuse the incomplete cache from Attempt 7.
- Confirm the complete TASK-025 11-file source snapshot still matches
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`
  before validation and remains unchanged afterward.
- Record all required dependency lock-file SHA-256 values and execute exactly
  one pinned `--locked-mode` restore into the TASK-026 shared cache. Stop if
  restore fails, any lock digest changes, or the expected locked dependency
  payload remains unavailable. Do not retry.
- Only after restore succeeds, execute exactly one source-bound locked
  `Release`/`win-x64` `--no-restore` build with one MSBuild node and shared
  compilation disabled.
- Only after that build succeeds, execute exactly one
  `focused-ordinary-yaml-single-stream` selector from the same build. The
  acceptance target is `9/9`, including the Scene timeout drain/finalization,
  non-Scene fail-closed deadline, default `require_complete`, and previously
  frozen `P2` cases.
- This attempt is validation-only. On the first restore, build, selector,
  cleanup, source-drift, lock-drift, cancellation, or ten-minute-bound failure,
  append an immutable `PARTIAL` Result and stop. Do not diagnose by rerun or
  modify source under this authorization.
- Preserve TASK-026 cleanup and evidence behavior: remove only the owned run
  workspace on terminal exit, retain bounded evidence and shared cache, and
  report cleanup failure without hiding the original result.
- Do not run Unity/MCP, Runtime deployment, real or representative resources,
  Full Rebuild, performance measurement, other focused suites, or full
  regression. Do not scan or clean the system temporary tree. Do not stage,
  commit, or push.
- Append an immutable Coder Result and stop. Only if restore, build, cleanup,
  and all `9/9` focused fixtures pass, hand the stable TASK-025 snapshot to
  `resdb.verifier.deep` for the already frozen repair recheck and its
  immediately adjacent regression surface.

### Coder Shared-Cache Validation Result - 2026-09-10 Attempt 8

- Status: `PARTIAL`. The one authorized shared-cache validation chain stopped
  at its first focused-selector failure. No retry, diagnosis execution, source
  correction, or additional suite was started.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot matched before validation and
  remained `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`
  afterward. The nine required dependency lock-file SHA-256 values also matched
  their pre-run values after termination.
- Changed files: none under this validation-only authorization. This Result is
  the only appended task-card evidence; implementation and focused fixtures
  were not modified.
- Restore: exactly one pinned locked-mode restore of the five source-bound
  projects into the TASK-026 shared cache. Exit `0`; no lock-file drift.
- Build: exactly one source-bound locked `Release`/`win-x64` `--no-restore`
  build with one MSBuild node and shared compilation disabled. Exit `0`,
  warnings `0`, errors `0`, elapsed `17.34s`.
- Focused selector: exactly one invocation of
  `focused-ordinary-yaml-single-stream`. Exit `1`; fixture execution did not
  begin, so the required `9/9` result was not reached.
- Original error: `ProjectServiceContractException: Project root is missing
  Assets.` The failure occurred while constructing the Project Service paths
  for the non-Unity synthetic validation root. It is retained without a
  repair-and-retry attempt.
- Cleanup/evidence: owned run `task025-shared-cache-attempt-8` was removed in
  `finally`; `cleanup_outcome=removed`, `cleanup_error=none`, and adjacent
  `.tmp-*`/`.bak-*` residue count was `0`. The bounded receipt is retained at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task025-shared-cache-attempt-8/result.json`.
- Post-run static checks: `git diff --check` exit `0` with only pre-existing
  line-ending notices; HEAD and branch were unchanged; staging remained empty.
- `NOT RUN`: any selector retry or implementation repair; other focused suites;
  full contracts/regression; Unity or Unity MCP; Runtime deployment; Full
  Rebuild; real or representative resources; external projects; performance
  measurement; system temporary-tree or protected generated-evidence scans.
- Protected state: existing local configuration, package/settings/bootstrap,
  generated evidence, historical task cards, and unrelated dirty state were
  not modified, cleaned, staged, committed, or pushed.
- Remaining risk: the Scene-timeout fixture correction still lacks passing
  execution evidence. The focused selector's synthetic project-root setup must
  be reconciled under a new explicit authorization before frozen `P1`/`P2`
  verification can proceed.
- Completed: the single authorized restore/build/selector chain, terminal
  cleanup, bounded evidence publication, drift checks, and immutable `PARTIAL`
  handoff.
- Next actor: `User/Planner`.
- Next action: decide whether to authorize a narrow synthetic-root fixture
  correction and one fresh bounded validation attempt. Do not hand this
  `PARTIAL` snapshot to `resdb.verifier.deep`.

### Planner Synthetic-Root Fixture Repair Authorization - 2026-09-11

- Preserve Attempt 8 and its `Project root is missing Assets.` selector-start
  failure as immutable `PARTIAL` evidence. The locked restore and source-bound
  build passed; no TASK-025 parser or fixture behavior was executed in that
  attempt.
- Authorize only the shared validation runner correction in
  `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`: immediately
  after creating its owned synthetic project root for non-storage focused
  selectors, create the three required empty directories `Assets`, `Packages`,
  and `ProjectSettings`. They must remain below the owned run workspace and
  must not contain a Unity project, package manifest, settings content, source
  assets, or generated evidence.
- Do not create or open a Unity project, start Unity/MCP, alter production path
  validation, change Project Service contracts, or modify any TASK-025
  implementation/fixture source. Do not change TASK-026 semantics, cache layout,
  ownership, cleanup, evidence, capacity, or dependency rules.
- Keep the existing synthetic-root path ownership and cleanup boundaries. If
  the focused selector requires any additional project content or a broader
  runner redesign, stop and append an immutable `PARTIAL` Result instead of
  expanding this authorization.
- Confirm the TASK-025 11-file implementation/test snapshot remains exactly
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`;
  record the shared-runner source change separately and preserve all nine lock
  digests.
- Use the TASK-026 shared validation workspace. Execute exactly one pinned
  `--locked-mode` restore, then exactly one source-bound locked
  `Release`/`win-x64` `--no-restore` build with one MSBuild node and shared
  compilation disabled, then exactly one
  `focused-ordinary-yaml-single-stream` selector from that build. The target is
  `9/9`.
- Stop on the first restore, build, selector, cleanup, source-drift,
  lock-drift, cancellation, or ten-minute-bound failure. Append an immutable
  Coder `PARTIAL` Result and do not retry or diagnose by another execution.
- Do not run Unity/MCP, Runtime deployment, real or representative resources,
  Full Rebuild, performance measurement, other suites, full regression, or a
  system temporary-tree scan. Do not stage, commit, or push.
- If restore, build, focused `9/9`, and cleanup all pass, append an immutable
  Coder Result and hand the stable snapshot to `resdb.verifier.deep` for the
  frozen TASK-025 repair recheck only.

### Coder Synthetic-Root Fixture Repair Result - 2026-09-11 Attempt 9

- Status: `COMPLETE` for the narrowly authorized validation-runner correction
  and its one bounded validation chain. The prior Attempt 8 selector-start
  failure was resolved by creating the required empty synthetic-root
  directories; no TASK-025 implementation or fixture semantics changed.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `0a287a414671c72dffa74bfc1e2650bf7a87c01b`, staging empty. The complete
  11-file TASK-025 implementation/test snapshot was
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`
  before and after the chain. All nine required dependency lock-file SHA-256
  values matched their pre-run values.
- Changed files in this repair:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  now creates, immediately below its owned synthetic project root, empty
  `Assets`, `Packages`, and `ProjectSettings` directories. No Unity project
  content, manifest, settings, source asset, or generated evidence is written.
  The task card received this append-only Result as the required evidence; no
  other implementation or fixture file changed.
- Static checks: the modified runner passed PowerShell AST parsing with `0`
  errors; its three required directory names were present; `git diff --check`
  exited `0` with only pre-existing line-ending notices; staging remained empty.
- Restore: exactly one pinned `--locked-mode` restore using the TASK-026 shared
  validation cache. Exit `0`; all nine lock digests remained unchanged.
- Build: exactly one source-bound locked `Release`/`win-x64` `--no-restore`
  build with one MSBuild node and shared compilation disabled. Exit `0`,
  warnings `0`, errors `0`, elapsed `18.40s`.
- Focused selector: exactly one invocation of
  `focused-ordinary-yaml-single-stream` from that build, against the owned
  synthetic root containing only the three empty directories. Exit `0`,
  fixtures `9/9`, and the output included
  `Focused ordinary YAML single-stream fixtures: 9/9`.
- Original errors: `none`.
- Cleanup/evidence: run `task025-synthetic-root-attempt-9` was removed by the
  terminal `finally` boundary; the bounded receipt records
  `status=success`, `original_error=none`, `cleanup_outcome=removed`, and
  `cleanup_error=none` at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task025-synthetic-root-attempt-9/result.json`.
  The run directory no longer exists and adjacent `.tmp-*`/`.bak-*` residue is
  `0`; shared cache was retained.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, historical task cards, and unrelated
  dirty state were not modified, cleaned, staged, committed, or pushed.
- `NOT RUN`: Unity or Unity MCP; Runtime deployment; real or representative
  resources; Full Rebuild; performance measurement; other focused suites; full
  regression; system temporary-tree scans; and any additional restore, build,
  selector, or repair attempt.
- Remaining risk: broader TASK-025 acceptance remains the responsibility of
  the frozen Verifier review; this Result proves only the authorized runner
  correction and the single `9/9` focused chain.
- Completed: runner correction, one locked restore, one locked build, one
  focused selector, cleanup/evidence publication, source/lock drift checks, and
  append-only handoff.
- Next actor: `resdb.verifier.deep`.
- Next action: perform the read-only TASK-025 repair recheck limited to the
  original `P1`/`P2` findings and immediately adjacent regression surface,
  bound to the source snapshot above. Do not expand into unrelated suites.

### Planner Closure - 2026-09-11

- Final disposition: `PASS`; TASK-025 is accepted and `DONE`.
- Verifier completed the frozen read-only repair recheck with no blocking
  findings. The reviewed 11-file implementation/test snapshot was
  `sha256:eebe045a1944f3d7fe5e969ab51523077e06dee4f1827e8a755fd3ccc8d1c10d`.
- The accepted evidence includes one locked restore, a source-bound
  `Release`/`win-x64` build with zero warnings and zero errors, and
  `focused-ordinary-yaml-single-stream` passing `9/9` from the same build.
- The original `P1` is closed: the file deadline covers Provider completion,
  same-stream drain, and source/meta identity finalization; Scene timeout keeps
  zero-Fact `file_timeout`/`valid_degraded` semantics with provisional Facts
  rolled back, while non-Scene timeout fails closed.
- The original `P2` is closed: the admitted v4 handoff is bound to strong
  source/meta identity, rejects reopen drift, and does not perform a second
  admission or ordinary fallback.
- The shared runner correction is accepted only as validation infrastructure:
  its owned synthetic root contains the three required empty project-shape
  directories and no Unity project content. It is recorded separately from the
  frozen 11-file TASK-025 digest.
- Unity/MCP, Runtime deployment, real or representative resources, Full
  Rebuild, performance measurement, other suites, full regression, and release
  acceptance remain `NOT RUN`; this closure makes no claim about them.
- No stage, commit, or push is part of this closure. Protected local state and
  unrelated dirty files remain untouched.
- Next actor: `User/Planner`.
- Next action: decide whether to persist the completed TASK-025/TASK-026 slices
  in a scoped commit, then align the next roadmap task separately.
