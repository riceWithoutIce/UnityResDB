# TASK-127: Summary/detail proof boundary design

## Status

DESIGN_COMPLETE — 2026-10-19. Strategy alignment accepted after TASK-126. The
design gate is complete; no production implementation or new runtime observation
was started.

- Parent task: `TASK-126`

## Execution Profiles

- Execution mode: subagent
- Coder: none
- Verifier: none
- Reasoning: inherit main session if a later design review is dispatched; no
  separate override.
- Selection reason: current scope is Planner/User design alignment. A later
  implementation task must declare its own Coder/Verifier roles and authorization.

## Objective

Define a safe boundary between the production validation summary and the detailed
diagnostic snapshot, then define the proof identity required before any publication
stage may reuse validation evidence. The design must preserve fail-closed behavior,
canonical logical digest bytes, degradation admission, and publication trust
boundaries while reducing unnecessary detailed materialization on the production
critical path.

Confirmed source facts from TASK-126:

- `Inspect` materializes assets, attempts, evidence and edges, then performs
  canonical ordered hash reads separately.
- Evidence materialization and its canonical hash query dominate the 4096-row
  generated samples; width is non-monotonic and no representative speedup is
  established.
- `IndexWorkerRuntime.ValidateCandidateDegradationPolicy` consumes `Assets` and
  `Attempts` for fail-closed degraded-candidate admission.
- Publisher candidate, copy, staging, final-generation and query-entry checks are
  distinct trust boundaries; their current repetition is required until proof
  lifetime and file binding are designed.

## Design deliverables

### D1 — Production validation summary

Specify the minimum `ValidationProof` fields and ownership:

- schema identity/version and coverage schema;
- candidate status and canonical logical-content SHA-256;
- database byte size and required aggregate counts;
- the exact Assets/Attempts view needed by degradation admission;
- integrity and validation completion state;
- source/build identity needed to bind the proof to the implementation.

The design must state which fields are immutable after validation, which caller
owns them, and how a missing or inconsistent field fails closed.

### D2 — Detailed diagnostic snapshot

Specify the opt-in `DetailedSnapshot` contract for Evidence, Edges and any other
row-level collections. Preserve deterministic ordering and exact nullable/value
encoding. Keep a test/diagnostic entry point that can compare detailed rows and
canonical digest against the existing behavior.

### D3 — Hash/materialization relationship

Evaluate, without implementing it, whether ordered reads can share one traversal
for materialization and canonical hashing. The design must enumerate:

- projection and ordering equivalence;
- null and legacy-schema encoding;
- memory-retention and allocation consequences;
- a shadow digest comparison needed before adoption.

No claim of a single-pass win is valid until these conditions are measured.

### D4 — Publication proof lifetime

Define candidate, copied staging, final generation, old-active and query-entry
proof identities. A proof reuse proposal must bind at least file SHA-256, file
size, schema identity/version, coverage schema, candidate status and logical digest.
The design must state which checks remain mandatory after a copy or active-pointer
read and what invalidates a proof.

## Constraints

- Design/documentation only. Do not modify production code, schema, SQL, indexes,
  queue capacity, Writer concurrency, transaction policy or SQLite parameters.
- Do not remove or weaken `Assets/Attempts` degradation checks, canonical digest
  validation, tamper rejection, cancellation handling, old-active preservation,
  staging validation or query-entry safety checks.
- Do not assume `Evidence/Edges` can be omitted from every production caller until
  all callers are mapped; retain explicit detailed diagnostics and test access.
- Do not claim generated timings represent Unity, ZT or Full Rebuild performance.
- No Unity, MCP, BatchMode, real-project indexing, package delivery, installation,
  commit, push, reset or cleanup of unrelated dirty/untracked state.
- Any implementation, measurement, proof reuse or API change requires a separate
  task and explicit authorization.

## Non-goals

No code refactor, new index, query merge, object pooling, lazy database connection,
publisher optimization, SQLite tuning, concurrency change or performance
acceptance decision.

## Acceptance Criteria

- [x] A written design maps every current `StagingDatabaseSnapshot` consumer to
  summary, detailed, or both paths.
- [x] The design preserves the Worker degradation-policy inputs and specifies
  fail-closed behavior for absent, stale or mismatched proof fields.
- [x] Canonical digest compatibility is defined for current, scoped, meta-coverage
  and legacy-compatible schemas.
- [x] Publication proof identities and mandatory checks are enumerated for all
  candidate/copy/staging/final/old-active/query boundaries.
- [x] The design names the smallest implementation slice and its focused
  correctness evidence, without authorizing that implementation.
- [x] Open uncertainties are ranked by structural impact and evidence cost.

## Gate Classification

- Functional hard gates: preservation of fail-closed degradation admission,
  canonical digest semantics and publication trust boundaries in the design.
- Evidence warnings: design is based on generated TASK-126 evidence and static
  consumer mapping; no runtime benefit is established.
- Functional verdict: `PASS` for the design gate
- Evidence status: `WARNING` — no implementation or runtime benefit claimed

## Verification

- Read-only source mapping of `StagingDatabaseSnapshot` consumers: complete.
- Read-only review of TASK-126 stable snapshot and evidence: complete; no rerun.
- SDK, build, Unity, MCP, measurement and external process: not run by design.

## Design Result — 2026-10-19

### Consumer mapping

The source mapping found the following production consumers:

| Consumer | Required data | Proposed path |
| --- | --- | --- |
| `IndexWorkerRuntime.ValidateCandidateDegradationPolicy` | Candidate status, provisional fact count, asset path/completeness/freshness, attempt path/class/provider/state/failure/elapsed/committed count | Summary + compact `DegradationView`; fail closed if any required row is missing or inconsistent |
| `FullRebuildIncrementalProduction` | Candidate status and coverage schema | Summary |
| `SourceEpochWorkerGate` | Candidate status, logical digest, database file SHA/length, coverage schema and bounded meta-coverage fields | Summary + later `PublicationBinding` |
| `FastFullRebuildCoordinator` / `SourceEpochWorkerGate` receipts | Candidate status, logical digest, database identity and bounded coverage evidence | Summary + publication binding |
| `ImmutableGenerationPublisher` | Candidate acceptance schema/status/digest, file SHA/length, coverage evidence; it currently reopens the database at each trust boundary | Summary/proof for values, but each mandatory boundary remains independently validated until a later proof-reuse task |
| `ValidatePublishedForQuery` | Schema/status and aggregate counts plus bounded coverage counts | Existing scalar query snapshot; it does not require detailed row materialization |
| Aggregator and Project Service contract tests | Full assets, attempts, evidence and edge rows for exact semantic assertions | Detailed diagnostic snapshot |

`CandidateCostDiagnostics` consumes aggregator metrics and optional validation
breakdown; it does not require detailed row collections. This mapping means
`Assets/Attempts` cannot simply disappear from the production result, while
`Evidence/Edges` are the first candidates for deferred materialization.

### D1 — ValidationProof shape

The proposed production proof is an immutable value containing:

- schema identity/version, fact schema and coverage schema;
- candidate status, baseline digest/count/removal count and retained last-known-good
  counts;
- asset, target-catalog, attempt, provisional-fact, evidence and edge counts;
- canonical logical-content SHA-256, integrity result and validated completion;
- bounded meta-coverage counts, paths and truncation flags for v2 coverage;
- a compact `DegradationView` with only the asset and attempt fields required by
  `ValidateCandidateDegradationPolicy`;
- source/build identity for the code that produced the proof.

The proof is immutable after `ValidateAndSnapshot` succeeds. A missing schema,
status, digest, count, integrity result or required degradation row is invalid;
the caller must reject the candidate rather than infer a default. File SHA-256 and
file length are not intrinsic database proof fields: they are added by a later
`PublicationBinding` after hashing the candidate file. The binding is path-free so
it can survive a durable copy.

### D2 — DetailedSnapshot shape

`DetailedSnapshot` remains an explicit diagnostic/test view containing the existing
ordered `Assets`, `Attempts`, `Evidence`, `Edges`, integrity results and bounded
coverage paths. It preserves current record types, ordering, nullable conversion,
legacy schema branches and logical digest output. The first implementation slice
must keep the existing detailed API available behind an explicit request, so tests
can compare old and new paths before any production caller is migrated.

The production validation path may return `ValidationProof` plus `DegradationView`
without materializing Evidence/Edges. A diagnostic request may open a separate
read-only connection and materialize the detailed view. No caller may receive an
empty collection as a silent substitute for data it currently uses.

### D3 — Hash/materialization relationship

The design permits a future single ordered traversal only when the following are
proven together:

1. The materialization projection and hash projection have identical ordering keys
   for every schema branch, including legacy v4 and meta-coverage v7.
2. Every hash field uses the current `AppendValue` string conversion, null handling,
   coverage markers and table labels in the exact current sequence.
3. The traversal does not retain unbounded Evidence/Edges merely to avoid a second
   read; bounded or diagnostic-only retention is explicit.
4. A shadow implementation produces byte-for-byte identical logical digests and
   list contents across empty, duplicate, stale, degraded, legacy, scoped and
   meta-coverage fixtures.

Until those checks pass, the safe design is separate proof hashing and opt-in detail
materialization. Inclusive child timers cannot establish the avoidable fraction.

### D4 — Publication proof lifetime

The proof identities are defined as follows:

- **Candidate**: `ValidationProof` plus candidate database file SHA/length; valid
  only while the candidate file is unchanged.
- **Copied staging**: a new binding after durable copy verifies exact file SHA/length;
  schema/status/coverage and logical digest still require the existing copy check.
- **Staging directory**: marker, manifest, file identity and database status are
  checked before directory commit.
- **Final generation**: immutable directory shape, marker, manifest, file SHA/length
  and database status remain checked after move.
- **Old active**: `ReadActive` continues to validate the old generation before a
  replacement; its proof cannot be substituted with the new candidate proof.
- **Query entry**: file identity and published metadata validation remain separate
  and cancellation-aware; query validation does not inherit a candidate proof.

The proof is invalidated by any file-byte change, length change, schema/coverage or
candidate-status mismatch, logical-digest mismatch, manifest mismatch, pointer
change, cancellation at a required boundary, or failed integrity/foreign-key check.
No proof reuse is authorized by this design card; a later implementation task may
measure a narrower reuse proposal after these identities are encoded and tested.

### Ranked implementation slices

1. Add an internal summary/degradation projection while preserving the detailed
   snapshot API and exact current output.
2. Add shadow comparison tests for summary counts, degradation admission, detailed
   rows and canonical digest across all supported schema branches.
3. Measure optional detailed materialization versus summary-only validation using a
   new bounded RunId; do not claim speedup from nested timers.
4. Only after that, consider a separate publication-proof reuse task or a shared
   ordered hash/materialization traversal.

Open uncertainties are limited to the memory/CPU tradeoff of retaining the compact
degradation projection, the exact overlap between hash and detail projections, and
the trust cost of copying proof identity. None is resolved by TASK-127 alone.

Functional design verdict: `PASS` for D1–D4 and the mapped current callers.
Evidence status: `WARNING` — design is based on static source mapping and generated
TASK-126 evidence; no implementation or runtime benefit is claimed.

## Next

- Actor: User/Planner
- Action: accept or revise the D1–D4 design boundary; create a separately
  authorized implementation task only after the fields, consumers and mandatory
  checks are accepted.
- Completed: TASK-127 design gate executed and recorded; no production code changed.
- Next actor: User/Planner.
- Next action: decide whether to authorize the smallest summary/degradation
  projection implementation slice.
