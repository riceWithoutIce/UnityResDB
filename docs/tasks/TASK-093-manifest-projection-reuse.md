# TASK-093: Manifest projection reuse

## Status

DONE

- Parent task: `TASK-090-zt-full-rebuild-acceptance`
- Design revision: 2026-10-14; `unsupported_resource` removed, exact incremental exclusion state separated from bounded user diagnostics.
- Current handoff: Attempt 5 independent finding-only review PASS/WARNING; original P1/P2 and documentation follow-up closed. Source/generated acceptance complete; writer and reviewer stopped. Editor, Runtime and representative/performance acceptance remain separate.
- Repair authorization: User authorized Attempt 5 on 2026-10-14 for the two Attempt 4 query findings and their immediate focused regressions; no broader query redesign is included.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: This slice changes the pre-activation Full Rebuild v2 coverage contract, the Manifest-to-route data boundary, and terminal evidence. Deep review is needed to preserve fail-closed behavior while reducing repeated acquisition.

## Objective

Implement the pre-activation Full Rebuild v2 Manifest projection boundary. A single bounded Manifest pass must form the `.meta` identity and external-object projection consumed by the candidate routes. The candidate must avoid reopening or reparsing `.meta` solely to reconstruct the same fields, while retaining source-content stability, coverage, publication, and query-truthfulness checks.

The implementation must support finite resource-level policy exclusions and must keep unexpected integrity or ownership failures task-level fail-closed. This task is a coherent source/test slice; it does not authorize a representative project run, Unity, Runtime deployment, or Full Rebuild acceptance.

## Scope

- `docs/contracts/fast-full-rebuild-v2.md`
- Manifest record/projection and reconciliation code under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`
- Candidate route consumers and bounded diagnostics required to carry the projection and exclusion summaries
- Focused contract fixtures and selector registration for the Manifest projection boundary
- Adjacent result, generation, and query wire readers only where required to preserve the declared v2 evidence binding

## Constraints

- Missing `.meta` remains a silent exclusion outside the v2 indexable denominator.
- Recognized conflicting `.meta` and bounded `meta_projection_overflow` are resource-level policy exclusions. The current classifier continues to treat otherwise unhandled extensions as `opaque`; this task does not add `unsupported_resource`. Policy exclusions are processed once, counted, sampled within the declared limit, and do not trigger retries or raw-content fallback.
- Unrecognized malformed `.meta`, ambiguous GUID, source or `.meta` I/O failure, identity instability, scope/path/ownership uncertainty, candidate validation failure, and publication failure remain task-level fail-closed outcomes.
- The projection contains only bounded GUID, resource-class, digest/length, and external-object fields. It must not retain raw `.meta` or source content.
- Incremental state retains minimal path/reason ownership needed for exact replacement/removal without loading an unbounded path set into memory. User diagnostics retain at most 32 sorted project-relative path samples per reason and a truncation flag; no per-resource file log or stack trace is permitted.
- Source content stability, Evidence, Fact/edge accounting, candidate validation, atomic publication, query completeness, cancellation, and cleanup semantics remain intact.
- Existing v1 wires, generations, and historical evidence remain unchanged. Existing v2 evidence does not prove this extension until the new focused chain passes.
- Preserve unrelated dirty/protected state. Do not read private Dataset or real project resources, launch Unity/Unity MCP, deploy Runtime, run Full Rebuild, run performance or full regression suites, or mutate any user environment variable.
- Coder is the only writer during implementation. Verifier is read-only and reviews the stable Coder snapshot. Do not stage, commit, push, or perform equivalent repository publication.

## Non-goals

- Large-YAML parsing or activation of a new large-YAML route
- Parallel resource scheduling, producer batching, SQLite policy changes, or database schema redesign beyond the wire fields required by this projection
- OS filesystem watching, offline diff reconstruction, or import-queue redesign
- Representative-project capture, ZT Client acceptance, Unity editor testing, Runtime installation, or performance acceptance
- Compatibility migration for released users; this is an unreleased pre-activation v2 extension

## Acceptance Criteria

- [x] Manifest parsing produces one bounded projection per eligible resource and route consumers use that projection without a second `.meta` read/parse for the same fields.
- [x] Projection limits are explicit; overflow produces `meta_projection_overflow` with bounded diagnostics and no retry or raw-content fallback.
- [x] Missing/conflicted and projection-overflow policy exclusions follow their declared resource-level semantics; otherwise unhandled extensions remain opaque; unexpected malformed, I/O, identity, ownership, candidate, and publication failures remain task-level fail-closed.
- [x] Exclusion state is exact for incremental replacement/removal while user-facing counters, bounded path samples, truncation flags, coverage identity, generation evidence, and query responses remain internally consistent and do not expose absolute paths or source contents.
- [x] Candidate, publication, and query completeness semantics distinguish policy exclusions from ordinary failures and preserve atomic publication.
- [x] Existing Source Epoch, worker-gate, projection-input, Dataset/ordinary route, and failure-attribution focused behavior remains green in the named adjacent suite.

Acceptance is limited to the declared generated coverage and named Worker Gate
adjacent suite; no separate projection-input, Dataset, or failure-attribution
suite rerun is claimed. See immutable Results and Verifier evidence limits below.

## Gate Classification

- Functional hard gates: projection/route equivalence, bounded exclusion semantics, fail-closed unexpected errors, evidence binding, candidate/publication integrity, and focused/adjacent test results.
- External prerequisites and scope: stable source snapshot, declared build toolchain, and available read-only Verifier; Unity, Runtime, private resources, and representative project are outside this task.
- Evidence or operational warnings: no Unity or representative run, no performance acceptance, no full regression, and bounded receipt/transcript limitations.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact command, test suite, or menu entry: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-projection-reuse -HardTimeoutSeconds 600`
- Expected duration: `<= 10 minutes`; if exceeded, notify the user and stop the current attempt unless this task explicitly makes elapsed time a release gate.
- Adjacent regression suite: `focused-source-epoch-worker-gate` (one named adjacent suite)
- In-scope fix/run budget and stop condition: one bounded Coder build/focused self-check allowance; frozen acceptance is one serial restore/build/focused chain, stop on first failure, preserve immutable evidence, and do not open Attempt 2 without a new authorization.
- Do not request a full regression by default.

### Attempt 4 authorization - 2026-10-14

User authorized correction of Attempt 3's three compiler errors and bounded
development self-checks before one new frozen acceptance chain. Within a
cumulative 600-second build/self-check allowance, correct CS8602 in
`ManifestReconcile.cs` and CS8418 at the two Aggregator disposal sites in
`ManifestProjectionReuseContractTests.cs`; directly related compile/wiring
corrections may be made without per-error approval. Preserve failure evidence
and do not weaken assertions or alter product semantics. This allowance is not
a requirement to consume the full budget and does not authorize unrelated tests.

After the source is stable, run the declared selector once with its 600-second
hard timeout, covering both build graphs, eight primary fixtures and nine named
worker-gate adjacent fixtures. The frozen chain stops on its first failure;
do not restart it. A complete stable PASS admits the declared independent,
read-only Verifier automatically. Semantic conflict, protected-state impact,
budget exhaustion or frozen-chain failure returns to User/Planner. Earlier
Attempt 1/2/3 Results remain immutable; no deployment, real resource read,
Unity operation, Full Rebuild, commit or push is authorized.

## Result

Coder appends a concise Result with changed files, source snapshot, schema/projection identity, exact build and selector outcomes, exclusion counts/limits, original errors, cleanup/evidence status, and remaining risks. A read-only Verifier returns one consolidated Verdict for Planner to append. Preserve earlier TASK-090 and v2 contract evidence; no result from this task retroactively passes a prior performance attempt.

## Next

- Actor: User/Planner
- Action: Align the next separately authorized Editor/Runtime/representative gate. TASK-093 source/generated acceptance is complete; no automatic deployment, real-project run or repository publication follows.

## Coder Result - Attempt 1 (PARTIAL, 2026-10-13)

- Changed files: `ManifestReconcile.cs`, `ProductionProjectService.cs`,
  `ProductionManifestScanner.Path.cs`, `SourceEpochProductionWorkerSession.cs`,
  `SourceEpochWorkerGate.cs`, `IndexWorkerRuntime.cs`,
  `../stable-reader-poc/src/UnityResDB.StableReader.Poc/IdentityOnlyAssetReader.cs`,
  `Program.cs`, `Run-Contract-Tests.ps1`, and new
  `ManifestProjectionReuseContractTests.cs`.
- Implemented bounded `ManifestMetaProjection`/external-object fields, one
  scanner projection, overflow policy callback, bounded in-memory exclusion
  samples, and projected identity/ordinary route consumption. The stable
  identity reader accepts a validated projection and reports zero meta content
  reads on that path. Existing fallback behavior remains for historical test
  records without a projection.
- Current source snapshot SHA-256: `162278d44596afa6727b58b0c2618d53f5e4d42b78bd672ab8d9d49e055963e4`.
- Direct Release `win-x64 --no-restore` build before the harness run: PASS,
  0 warnings / 0 errors.
- Required selector:
  `focused-manifest-projection-reuse -HardTimeoutSeconds 600`: PARTIAL. The
  bounded runner stopped during its harness build on the first error,
  `ManifestProjectionReuseContractTests.cs(57,13) CS8602`; no focused fixture
  executed. The nullable issue was corrected after the stop, but the selector
  was not rerun under the one-attempt boundary.
- No Unity/MCP, Runtime, representative resources, Full Rebuild, stage,
  commit, push, or protected-state cleanup was performed. The runner's owned
  validation run was cleaned by its failure path.
- Remaining risks: the projection extension is not yet verified end to end;
  v2 result/generation/query wire publication fields still need a focused
  ownership review, unsupported-resource classification has no production
  source class yet, and the corrected focused selector requires a new
  authorized attempt.
- `next_handoff`: owner `User/Planner`; action `authorize Attempt 2` for one
  corrected harness build/focused chain; gate `focused-manifest-projection-reuse`
  must complete before Verifier review; dispatch_status `awaiting_authorization`.

## Coder Result - Attempt 2 (PARTIAL, 2026-10-14)

- Branch `codex/resdb-development`; HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Additional changed files: Fact Aggregator `AggregatorContracts.cs`,
  `AggregatorDatabase.cs`, `ImmutableGenerationPublisher.cs`.
  Added candidate summary/path tables and snapshot fields for unsupported
  resources and projection overflow; generation producer fields are partially
  connected. Attempt 1 changes and historical evidence remain intact.
- Validation command executed once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-projection-reuse -HardTimeoutSeconds 600`.
- Run ID `20261013T160119242Z`; source snapshot SHA-256
  `cb3b81aa6037101fcfac1dfccec371f17f02ef279d609c189e3487c21f731469`.
- Harness and Production pinned locked restore: PASS. Both Release/win-x64
  builds: PASS, 0 warnings / 0 errors. Focused projection fixtures: 3/3 PASS.
  Elapsed `37436ms`; original_error `none`; cleanup `removed`, cleanup_error
  `none`. Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261013T160119242Z/result.json`.
- These three fixtures cover scanner projection, identity-reader reuse, and
  a direct projection-limit rejection. They do not prove ordinary route
  equivalence, policy overflow publication, result/receipt/query wire binding,
  incremental exclusion updates, or the named adjacent worker-gate suite.
- Design blockers found before declaring task completion: the production
  classifier deliberately maps every other extension to the supported `opaque`
  route, so no existing unsupported production class may be excluded without
  choosing a new product rule. Separately, existing incremental exclusion
  accounting restores a complete path set from the database, while the new
  reasons only store bounded samples; an affected path outside the sample
  cannot currently be distinguished from a never-excluded path for exact
  count replacement. A bounded membership representation or an explicit
  incremental accounting rule must be selected before extending this wire.
- Implementation remains incomplete and unfit for activation: the candidate
  completion message does not yet transmit the new counts, strict generation
  parse/equality and result/receipt/query consumers are not fully extended,
  hot-path path sets remain unbounded, and the edge-count overflow currently
  reports `meta_projection_invalid` rather than the required skip reason.
  No claim of end-to-end acceptance or performance improvement is made.
- NOT RUN: adjacent suite, Unity/MCP, real/private resources, representative
  capture, Full Rebuild, Runtime release/install, full regression, performance,
  stage/commit/push. No user environment variable was modified.
- `next_handoff`: owner `User/Planner`; action `align unsupported policy and
  exact incremental accounting before authorizing further implementation`;
  gate `task completion and Verifier admission deferred`; dispatch_status
  `design_alignment_required`. No Attempt 3 was started.

## Coder Result - Attempt 3 (PARTIAL, 2026-10-14)

- Branch `codex/resdb-development`; HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. Earlier Attempt 1/2
  results and evidence were preserved. The 2026-10-14 design revision was used:
  unknown extensions remain opaque; no `unsupported_resource` exclusion remains
  in the implementation.
- Changed source files in this attempt: `ManifestReconcile.cs`,
  `ProductionProjectService.cs`, `ProductionManifestScanner.Path.cs`,
  `SourceEpochProductionWorkerSession.cs`, `SourceEpochWorkerGate.cs`,
  `FullRebuildIncrementalProduction.cs`, `IndexWorkerRuntime.cs`,
  `FastFullRebuildProduction.cs`, `ExternalGenerationQuerySession.cs`,
  `ExternalProjectQueryManager.cs`, `ManifestProjectionReuseContractTests.cs`,
  `FullRebuildMetaCoverageContractTests.cs`, `Program.cs`; Fact Aggregator
  `AggregatorContracts.cs`, `AggregatorDatabase.cs`,
  `SingleWriterFactAggregator.cs`, `ImmutableGenerationPublisher.cs`; Stable
  Reader `IdentityOnlyAssetReader.cs`; Editor `UnityResDBExternalQueryRun.cs`.
  The existing selector registration from Attempt 1 was retained.
- Implemented source changes, not yet proven by execution: explicit edge,
  UTF-8 field and conservatively bounded serialized-projection limits;
  `meta_projection_overflow` reason; projection GUID/length invariants; v2-only
  scanner projection output; a strong file-identity digest binding the accepted
  projection to later meta leases. The digest is compact identity evidence and
  does not retain raw content. Identity-only and ordinary YAML routes reuse
  the accepted projection while retaining identity validation.
- Exact exclusion membership is streamed as per-path/reason Aggregator
  mutations to the candidate database. Completion derives exact counts and
  at most 32 ordered samples using SQL. Incremental replacement removes the
  previous reason for each affected path before recording the new reason;
  the predecessor database remains preserved. Full excluded-path memory
  restoration was removed. In-memory production diagnostics retain only
  bounded samples and counters.
- Connected overflow count/path/truncation evidence through strict generation
  parse/equality, logical database digest, worker receipt/result, query context,
  negative/reverse-query incomplete reasons, and the Editor reason reader.
  Legacy v1 output does not emit the new fields.
- Prepared eight focused fixtures covering scanner projection, projected
  identity reuse, edge/UTF-8 limits, same-length/timestamp identity replacement,
  scanner overflow with opaque admission, exact incremental mutations outside
  32 samples, and production ordinary/opaque equivalence with
  publication/receipt/result/query binding. Selector also dispatches the nine
  named `focused-source-epoch-worker-gate` adjacent fixtures.
- Unique validation command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-projection-reuse -HardTimeoutSeconds 600`.
  Run ID `20261014T021822588Z`; source snapshot SHA-256 before and after the
  command `2b8c69a8fff2f5db7df02e54d615139cebe0f8fdfebe9d42e70eed8b0c76dca1`.
- Harness pinned locked restore PASS; Harness Release/win-x64 build FAIL,
  exit 1, 0 warnings / 3 errors: `ManifestReconcile.cs:277` CS8602 (nullable
  meta fingerprint after a helper assertion), and
  `ManifestProjectionReuseContractTests.cs:202,222` CS8418 (synchronous `using`
  on `SingleWriterFactAggregator`, which requires asynchronous disposal).
  Production restore/build and focused/adjacent fixtures were NOT RUN. The
  runner stopped at this first failing build; no subsequent repair or retry
  was made.
- Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261014T021822588Z/result.json`;
  status `failure`, elapsed `21732ms`, original_error
  `dotnet failed with exit code 1.`, cleanup `removed`, cleanup_error `none`.
  Owned run root is absent. Source digest and HEAD did not drift; staging
  remained empty; persistent environment remained unchanged.
- Remaining risks: implementation is not compilable at this frozen snapshot
  and cannot be activated. None of the new eight fixtures or the nine adjacent
  fixtures has executed; production route equivalence, incremental exactness,
  publication/wire behavior and Editor reader compatibility remain unproven.
  No performance improvement or representative acceptance is claimed.
- NOT RUN: Verifier, other suites/full regression, Unity/Unity MCP, real or
  private resources, Dataset capture, Runtime release/install, Full Rebuild,
  performance, stage/commit/push. No protected local state was changed.
- `next_handoff`: owner `User/Planner`; action `decide a separately recorded
  compile-only repair attempt for the three listed errors and one bounded
  verification chain`; gate `build and focused/adjacent must pass before
  read-only Verifier admission`; dispatch_status `returned_after_first_failure`.

## Coder Result - Attempt 4 (PASS, 2026-10-14; Verifier pending)

- Branch `codex/resdb-development`; HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. Attempt 1/2/3
  records and evidence remain immutable. Source snapshot before self-check,
  frozen acceptance and after acceptance:
  `b4f2edda806d438716990526cc70f15321efe42337895d5940ac9c332e2e7b3c`.
- Changed tracked-source surfaces in this attempt: `ManifestReconcile.cs`
  explicitly unwraps the required accepted meta fingerprint before the length
  invariant; `ManifestProjectionReuseContractTests.cs` makes the exact-state
  fixture asynchronous and uses `await using` at both Aggregator sites.
  Assertions, fixture counts, product semantics and production wire behavior
  were not weakened or changed. The entire Attempt 3 implementation remains
  part of the frozen snapshot being handed off.
- Development build-only self-check command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task093-attempt4-build-selfcheck.ps1`.
  It uses the existing owned validation toolchain, pinned locked restore and
  serial Release/win-x64 `--no-restore --no-incremental` build for Harness and
  Production graphs; no selector ran in the self-check. Both graphs passed
  with 0 warnings / 0 errors. Run ID
  `task093-a4-build-20261014T022451530Z`; elapsed `33649ms` within the cumulative
  600-second allowance; no failed self-check or subsequent source correction.
  Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task093-a4-build-20261014T022451530Z/result.json`.
- Exactly one frozen acceptance command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-projection-reuse -HardTimeoutSeconds 600`.
  Run ID `20261014T022606080Z`; exit 0; elapsed `37246ms`.
  Harness/Production pinned locked restore and serial Release/win-x64
  `--no-restore` builds PASS, 0 warnings / 0 errors. Projection primary
  fixtures 8/8 PASS; named Source Epoch worker-gate adjacent fixtures 9/9 PASS.
  No frozen-chain retry occurred.
- Executed evidence covers the bounded one-pass scanner projection,
  identity-only reuse without meta content reading, edge/UTF-8 bounds,
  same-length/timestamp meta replacement fail-closed, scanner overflow before
  source reading with unknown extensions still opaque, exact on-disk
  incremental replacement/removal beyond the 32 user samples, production
  ordinary/opaque routes with matching Fact/edge/Evidence against the existing
  reader route, and overflow generation/receipt/result/query-wire binding.
  The named adjacent suite retains its nine original assertions.
- Frozen evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261014T022606080Z/result.json`.
  Both receipts report `success`, original_error `none`, cleanup `removed`,
  cleanup_error `none`; both owned run roots are absent. Frozen evidence
  records primary 8/8 and adjacent 9/9, source digest consistency and persistent
  environment `unchanged`. Lock/source checks passed; HEAD and staging did not
  change. Unrelated historical dirty/protected state was preserved.
- Remaining limitations: this is generated source/focused evidence, not
  representative or performance acceptance. The Editor query reason-reader
  change was reviewed as a source adjustment but was not executed inside
  Unity. Existing v2 historical generations do not retroactively prove this
  extension. Independent read-only Verifier review is still pending; Runtime
  activation and real-project acceptance remain separate gates.
- NOT RUN: independent Verifier, other suites/full regression, Unity/Unity
  MCP, real/private resources, Dataset capture, Runtime release/install,
  representative Full Rebuild, performance, stage/commit/push. No persistent
  user environment variable was written.
- `next_handoff`: owner `Planner -> independent read-only Verifier`;
  action `review this stable frozen TASK-093 snapshot and original frozen
  scope`; gate `8/8 primary and 9/9 named adjacent passed; source identity
  above must remain unchanged`; dispatch_status `ready_for_verifier`.

## Verifier Result - Attempt 4 (FAIL / WARNING, 2026-10-14)

Independent read-only `resdb.verifier.deep` review completed. No BLOCKER under
the user's review classification; two frozen-scope findings require disposition.
The source snapshot was independently recomputed as
`b4f2edda806d438716990526cc70f15321efe42337895d5940ac9c332e2e7b3c`;
task-card digest and HEAD matched the frozen handoff. No file or Git mutation
was performed by Verifier.

1. [P1] `ExternalGenerationQuerySession.cs:525` Dependencies completeness SQL
   joins `assets` and checks only large-YAML deferral. A resource excluded by
   projection overflow has no asset row. For admitted A -> excluded B, where
   B's unknown outgoing relations may include C, A's depth-two Dependencies
   can therefore return B and `analysis_complete=true`. The query manager at
   `ExternalProjectQueryManager.cs:950` emits that value, while exclusion
   reasons are added only to References. This violates required Dependencies
   coverage truthfulness. The focused fixture covers References and negative
   Get, not this path. Preserve independently provable complete results;
   otherwise return incomplete with the applicable exclusion reason.
2. [P2] Query Context (`ExternalGenerationQuerySession.cs:158`), Status
   (`ExternalProjectQueryManager.cs:731`) and normal response envelope
   (`ExternalProjectQueryManager.cs:1009`) do not expose the frozen exclusion
   count/sample/truncation evidence. Context has counts but no sample or
   truncation members; database/generation/receipt/result bindings exist.
   Contract section 5.2 and task acceptance require query coverage to carry
   this evidence. Existing fixtures assert reason/false but not these fields.

Positive evidence: the one-pass bounded Manifest projection and production
ordinary/identity-only consumption with strong identity binding were confirmed;
limits are 1024 external objects, 16 KiB UTF-8 per field, and a conservative
1 MiB serialized projection. Overflow has no retry/raw fallback; unknown
extensions remain opaque. Exact exclusion membership is on disk, SQL derives
counts and LIMIT 32 samples, and sample-outside incremental replacement retains
the predecessor. Generation parse/equality/digest and receipt/result fields
are connected; v1 omits new fields. Existing publication/cancellation integrity
boundaries and the declared adjacent fixtures remain intact.

Frozen receipt confirms success, primary 8/8, adjacent 9/9, 37.246 seconds,
cleanup removed and persistent environment unchanged. Build-only receipt is
success/33.649 seconds. Selector dispatch requires both build graphs first;
full build transcripts were not retained, so 0 warnings/errors is a Coder
declaration not independently provable from the short receipt.

FOLLOW-UP: an acceptance bullet in `fast-full-rebuild-v2.md` still mentions
explicitly unsupported resources, inconsistent with the opaque design revision.
This documentation mismatch is not a BLOCKER.

NOT RUN: restore/build/test repeats, Unity/MCP, real/private resources, Dataset,
Runtime release/install, representative Full Rebuild, performance, full
regression, stage/commit/push. Editor reader review was static only. No actual
project performance or release acceptance is claimed.

Completed: independent frozen-scope review; Coder PASS is not task acceptance.
Next actor: User/Planner.
Next action: decide disposition of both findings; no repair or recheck started.

## Attempt 5 repair authorization - 2026-10-14

User authorized a narrow repair attempt covering only:

- Dependencies completeness when a projection-overflow exclusion is an unknown
  intermediate node; preserve complete results only where the required relation
  coverage remains provable, otherwise return incomplete with the applicable
  reason.
- Query status/context/normal response propagation of exclusion counts, bounded
  samples, and truncation flags already present in the generation evidence.
- The two direct focused regressions and the named adjacent Worker Gate suite.
- Cleanup of stale `unsupported_resource` acceptance wording in the v2 contract,
  consistent with the agreed opaque classifier boundary.

The repair must preserve the existing projection, exact database exclusion
membership, publication atomicity, v1 omission, and fail-closed semantics. It
must not add unrelated query behavior, run Unity/Runtime/Full Rebuild, read
real/private resources, or perform repository publication. The Coder may run
bounded in-scope compile/wiring corrections; after a stable result, the parent
will start the read-only Verifier recheck automatically. A new frozen chain
stops on its first failure and does not open Attempt 6 automatically.

## Coder Result - Attempt 5 (PASS, 2026-10-14)

This immutable result is limited to the two Attempt 4 findings and their direct
regressions. It is not independent task acceptance or operational acceptance.

- Branch: `codex/resdb-development`.
- HEAD: `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; unchanged.
- Staging: empty before/after; no stage, commit or push.
- Stable source snapshot:
  `e2c41ffd0aa50767c45b9e2cd685e81eac93ce48b1348153dd83b6255cdc2400`.
- Attempt-owned source changes:
  - `ExternalGenerationQuerySession.cs`: required Dependencies intermediate
    coverage observes missing targets as unprovable when exclusion evidence
    exists, while preserving complete terminal-depth edges and independent
    admitted-only chains. Deferred and policy-exclusion reasons are distinct.
    Query context reads exact counts and at most 32 ordinal samples per reason,
    validates truncation/membership counts and binds them to its generation.
  - `ExternalProjectQueryManager.cs`: schema-3 Status and normal envelopes carry
    both reason-specific counts, bounded path samples and truncation flags.
    Schema-1/schema-2 response branches remain unchanged.
  - `Editor/Query/UnityResDBExternalQueryRun.cs`: schema-3 strict envelope parsing
    accepts and validates those six summary members; preserved document retains
    them. Schema-1/schema-2 exact member sets remain unchanged. This Editor
    consumer change was reviewed statically, not executed in Unity.
  - `ManifestProjectionReuseContractTests.cs`: original eight fixtures remain;
    two direct fixtures added, focused count now ten. They prove depth-one
    completion versus depth-two overflow incompleteness with the exact reason,
    independent admitted-chain completion, normal graph wire decisions, both
    summaries with 40 exclusions and empty summaries, count/32 ordered sample/
    truncation propagation through Context/Status/Get, rejected generation
    summary drift and schema-1 omission.
- Record/artifact changes: this task-card append and ignored compile-only
  `.codex-artifacts/task093-attempt5-build-selfcheck.ps1`. The parent-authored
  stale contract-wording cleanup precedes and is included in the stable snapshot;
  Coder made no additional contract or roadmap edits.

Validation:

1. Bounded compile/wiring self-check:
   `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task093-attempt5-build-selfcheck.ps1`.
   Both Harness and Production pinned locked restores and serial Release/win-x64
   `--no-restore --no-incremental --disable-build-servers -maxcpucount:1`
   builds passed, 0 warnings/errors; exit 0. No selector ran in this self-check.
   Run `task093-a5-build-20261014T025646439Z`; elapsed 59,694 ms;
   evidence `.codex-artifacts/unityresdb-validation/evidence/project-service/task093-a5-build-20261014T025646439Z/result.json`.
2. Exactly one frozen chain:
   `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-projection-reuse -HardTimeoutSeconds 600`.
   Both graphs' locked restores and Release/win-x64 builds passed with 0
   warnings/errors; primary 10/10 and named Source Epoch Worker Gate adjacent
   9/9; exit 0. Run `20261014T025805501Z`; elapsed 55,405 ms;
   evidence `.codex-artifacts/unityresdb-validation/evidence/project-service/20261014T025805501Z/result.json`.

Both evidence receipts: `status=success`, `original_error=none`,
`cleanup_outcome=removed`, `cleanup_error=none`; both owned run roots are absent.
Source/lock identities did not drift, and persistent user/machine environment
was unchanged. The post-run source digest still matches the frozen evidence.
No first-failure repair/retry or automatic Attempt 6 occurred.

Preserved boundaries: exact on-disk exclusion membership, bounded user
diagnostics, unknown-extension opaque classification, projection limits,
publication atomicity, v1 omission and existing worker lifecycle checks.

NOT RUN: Unity/MCP, Editor execution, Runtime release/install, real/private
resources, Dataset or operational capture, Full Rebuild, performance testing,
other suites/full regression, repository publication, or protected-state cleanup.
Remaining risk: generated source fixtures and build evidence establish the
declared query behavior only; actual project speed/Editor/release acceptance
remains separately unverified. Missing intermediate GUIDs cannot be mapped to
excluded paths, so applicability is conservatively reported only when required
outgoing coverage is unprovable; no unbounded mapping was added.

`next_handoff`: owner `Planner -> independent read-only Verifier`;
action `finding-only review of the two Attempt 4 findings and nearest regression`;
gate `stable snapshot above; 10/10 primary and 9/9 named adjacent passed`;
dispatch_status `ready_for_verifier_recheck`. Coder did not start Verifier.

## Verifier Result - Attempt 5 (PASS / WARNING, 2026-10-14)

Independent read-only finding-only review closed both Attempt 4 findings and
their immediate regressions. No finding remains open; review stopped without
starting another comprehensive audit.

- P1 closed: Dependencies examines required intermediate-node coverage. Missing
  intermediate GUIDs with unprovable outgoing coverage and policy exclusions
  return incomplete with the applicable reason. Recursion ends at
  `maxDepth - 1`, preserving provable terminal-depth edges and independent
  admitted-only chains. Direct fixtures cover depth-one completion, depth-two
  overflow incompleteness, exact reason and normal graph wire propagation.
- P2 closed: Context reads both exclusion summaries using exact database member
  counts and sorted `LIMIT 32` samples, validates truncation, and binds all
  summary members to the generation. Schema-3 Status and normal envelopes carry
  six summary fields. Direct fixtures cover both reasons with 40 and zero
  exclusions, ordered samples/truncation, Context/Status/Get propagation,
  rejected generation-count drift and schema-1 omission. Schema-1/schema-2
  producer and Editor exact-member boundaries remain intact; the Editor
  schema-3 reader accepts and validates the fields and retains the document.
- Documentation follow-up closed: v2 contract acceptance now describes overflow
  exclusion and preserves other unknown extensions as opaque.

Independently recomputed source snapshot:
`e2c41ffd0aa50767c45b9e2cd685e81eac93ce48b1348153dd83b6255cdc2400`.
Frozen task-card SHA-256 before this Planner append:
`c4bb893c0359db87deb93de97dec185a5f1234e70f490ae0eb5365a5acad54c7`.
HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11` matches the handoff.
Frozen receipt `20261014T025805501Z` is success and binds the source above:
primary 10/10, named adjacent 9/9, 55.405 seconds, cleanup removed and persistent
environment unchanged. Build-only receipt is also success with matching source.
Both exact owned run roots are absent. Runner dual-graph prerequisites and
selector-count constraints match the declared validation.

Evidence status remains WARNING: complete build transcripts were not retained;
dual-graph locked restore/build, exit 0 and 0 warnings/errors remain Coder
declarations supported by successful receipts and runner paths, not independent
rerun proof. Editor consumer review was static. Exclusion paths do not retain
GUIDs, so reason attribution for missing intermediate nodes is conservative;
no unbounded GUID/path mapping was introduced.

NOT RUN: restore/build/selector repeats, Unity/MCP, Editor execution, Runtime
release/install, real/private resources, Dataset, Full Rebuild, performance,
other suites/full regression, persistent environment registration or repository
publication. Verifier modified no source, task card, evidence or Git state.

Completed: TASK-093 source/generated acceptance and original-finding recheck.
Next actor: User/Planner.
Next action: align a separately authorized operational gate; TASK-090 complete
index and <=600s acceptance remain open. No automatic retry, deployment or run.
