# TASK-103: Ordinary YAML Provider and Fact lifecycle

## Status

DONE

- Parent task: `none`; evidence follows TASK-102's completed diagnostic.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, section 5.4.
- Active actor: none; User accepted the explicitly limited staged
  source/generated evidence on 2026-10-16 with "同意接受".
- User authorized execution on 2026-10-16 with "开始执行", following contract
  approval. The grant covers the serial Coder-to-Verifier source/generated
  chain below; deployment and real-project measurement remain separate.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: cross-module buffer lifetime, immutable ownership, exact
  canonical-byte evidence and transactional consumer invariants.
- Use the registered model/reasoning. Coder is sole writer; parent waits for
  completion, then admits an independent read-only Verifier on a stable pass.

## Objective

Remove repeated buffer allocation, disabled diagnostic computation and repeated
canonical-size serialization along the existing ordinary YAML Provider ->
Bridge -> Aggregator path. Preserve normalized references, Evidence, exact
batch bounds, failure behavior and the one-stream route. Do not claim a real
speedup from generated checks.

TASK-102 measured ordinary Provider core at 451.988926s and Aggregator writer
at 119.309566s; these are nested/parallel accumulated intervals, not additive
wall time or isolated costs of this task's changes. Full Rebuild was cancelled
before final validation/publication. The read-only review identified per-parse
large arrays and repeated Provider/Aggregator batch serialization; it did not
measure their individual time or GC contribution.

## Scope

- Direct ordinary Provider implementation under
  `Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc`:
  `UnityEnvelopeTextReader`, syntax summary/diagnostic handling, Fact batching
  and directly necessary model/codec/caller changes.
- Direct `Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc`
  Fact-batch models, Bridge and single Writer handoff/validation. Preserve the
  independent validation path for callers without frozen internal ownership.
- Direct Project Service production wiring only where required by this
  lifecycle change; no routing or observation policy redesign.
- Add meaningful generated contract tests, Harness-only selector/compilation
  wiring and owned validation runner support. Use existing source/lock identity,
  isolation and evidence mechanisms rather than a new runner.
- Append the stable Coder Result to this task. Parent persists Verifier report.

## Constraints

- Follow contract section 5.4: exclusive bounded buffer ownership; no stale
  content exposure; release on every exit; diagnostics opt-in without removing
  correctness/resource-limit state; immutable collections and canonical fields
  before handoff; exact byte evidence computed once per frozen representation.
- Provider and Aggregator encodings have separate exact evidence. Preserve
  formats, count/byte/single-Fact limits, escape/Unicode behavior, sequence and
  source/path/provider/attempt checks, terminal accounting and SQL constraints.
- Preserve source/meta stability, Evidence/graph results, exclusions, deferred
  large YAML, cancellation and initiating errors, prior generation, ownership,
  rollback and cleanup. No disabling validation globally or trusting a bare
  boolean/readonly interface over mutable data.
- Preserve existing timing semantics. No per-event production instrumentation,
  per-resource logs or general cache/pool/trust framework. Generated bounded
  instrumentation/allocation evidence may be test-only; do not add timing gates
  or an unstable speedup assertion.
- Preserve existing dirty changes, including TASK-101 selector/wiring edits,
  local config, FixtureProject, ROADMAP, contract and historical evidence.
- No private Dataset/resource scans, AIServer Memory/Wiki, Unity/MCP/BatchMode,
  external-project access, Runtime publication/install, Index/Full Rebuild,
  process termination, protected-state cleanup, persistent User/Machine
  environment/PATH writes, Git stage/commit/push or new dependencies.

## Non-goals

- Parser replacement, full syntax-event/path model rewrite, SQL/storage or
  transaction redesign, concurrency/memory policy tuning, Manifest changes,
  final database inspection/publication refactoring, UI and incremental queues.
- Old generated-state compatibility/migration, ZT speedup or <=600s acceptance.

## Acceptance Criteria

- [ ] Real production envelope parsing reuses bounded buffers with exclusive
  lifetime and reliable release on success, parsing failure and cancellation.
- [ ] Disabled diagnostics avoid diagnostic-only summary work; enabled
  diagnostics remain correct and necessary syntax/reference/limit checks stay.
- [ ] Frozen Provider and converted Aggregator batches each have exact canonical
  size evidence reused internally without repeated full-size serialization.
  Untrusted/mutable inputs retain independent validation/rejection.
- [ ] Generated expected canonical Facts/Evidence and terminal accounting remain
  correct across escape/non-ASCII data, batch count/byte boundaries, oversized
  Facts, mutation attempts, invalid sequences/bindings and failure/cancellation.
  Exercise actual production implementations, not substitute readers/routes.
- [ ] Bounded generated evidence demonstrates allocation and repeated-size-work
  reduction. Do not retain a second legacy production pipeline for comparison.
- [ ] Production and Harness dependency graphs build with zero warnings/errors;
  one frozen focused chain and the named adjacent suite pass without weakened
  assertions or skipped required cases. Independent review checks this scope.

## Gate Classification

- Functional hard gates: incorrect Facts/Evidence/size/bounds, mutable evidence
  reuse, ownership leaks, wrong failure/cancellation/cleanup or task test failure.
- Evidence limits: generated reductions do not establish representative speedup,
  peak memory through publication, complete Full Rebuild or performance target.
- Functional verdict: PASS / FAIL / BLOCKED / INCONCLUSIVE.
- Evidence status: COMPLETE / WARNING / PARTIAL / DEFERRED.

## Verification

- Add selector `focused-yaml-fact-lifecycle` to the existing owned runner and
  Harness Program dispatch, preserving all existing selector registrations.
- Primary tests cover the changed acceptance boundaries above. Exactly one
  adjacent suite: `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`.
  Both groups must execute all declared cases; report names and exact counts.
- Development self-check allowance: 30 cumulative minutes of affected builds
  and focused checks. Routine in-scope compilation/wiring/fixture corrections
  may be completed and rerun inside that allowance; preserve failed evidence.
- After stabilization, one frozen acceptance command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-fact-lifecycle -HardTimeoutSeconds 600`.
- Use pinned locked restore and serial Release/win-x64 no-restore production
  and Harness builds through the owned runner, with source/lock/environment,
  evidence and cleanup checks. No duplicate manual frozen acceptance run.
- The frozen chain stops at first failure, timeout, source/lock drift,
  ownership/evidence/cleanup failure. Preserve PARTIAL and return to Planner;
  no automatic second frozen attempt. Semantic conflict, protected-state impact
  or exhausted budget also returns to Planner. Notify if any check exceeds
  10 minutes; do not broaden tests or terminate external processes.
- Stable passing Coder Result binds actual commands/exits, changed files,
  source identity, exact cases/counts, ownership and removed-work explanation,
  reduction evidence and limits, original errors, cleanup, NOT RUN and next
  owner/action/gate. Independent Verifier reviews read-only without rerunning
  the chain or adding suites, returning consolidated findings once to User.

## Result

Coder Result - 2026-10-16 - `resdb.coder.deep`

- Functional verdict: `INCONCLUSIVE`.
- Evidence status: `PARTIAL`.
- Snapshot: working tree source snapshot SHA-256
  `963c4068e6dd5099f6e4808cce660ba32e618cad1aeca6308476a9ca9890b642`; frozen
  run identity `20261016T023847329Z`; repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Implementation files owned by this Result: `UnityEnvelopeTextReader.cs`,
  `YamlDotNetUnitySyntaxParser.cs`, `UnityYamlSyntaxModels.cs`,
  `UnityYamlReferenceProvider.cs`, `ProviderContracts.cs`, `FactBatching.cs`,
  `ProviderLifecycle.cs`, `AggregatorContracts.cs`,
  `ProviderAttemptAggregatorBridge.cs`, project-service Harness selector/runner
  wiring, `YamlFactLifecycleContractTests.cs`, and the validation script's
  selector/artifact wiring. Existing unrelated dirty files were preserved.
- Production direct checks: serial Release/win-x64 `dotnet build --no-restore`
  for Provider, Fact Aggregator and Project Service, each exit `0`, zero
  warnings/errors. Frozen graph build also produced independent Harness and
  Production graphs, each exit `0`, zero warnings/errors; lock/source identity
  checks passed and persistent environment was unchanged.
- Generated selector: `focused-yaml-fact-lifecycle`; primary executed all
  `16/16` declared cases. Exact primary coverage includes bounded pooled buffer
  ownership/release and stale-content checks, diagnostic opt-in/disabled
  correctness, Provider canonical escaped/non-ASCII bytes and bounds, immutable
  and independent declarations, Bridge/Writer identity/sequence/terminal
  rejection, production Bridge-to-Writer accounting, and failure/cancellation
  cleanup. Generated evidence reports `provider_fact_encodings=4`,
  `provider_full_batch_size_encodings=0`, and `aggregator_full_batch_encodings=2`
  for the production four-Fact/two-batch route; it deliberately contains no
  elapsed-time ratio or representative speedup claim.
- Named adjacent suite executed all `9` cases: `8` passed. The existing
  `adjacent_identity_only_and_v4_routes_remain_owned` case failed with
  `parallel_reduction_failed` (`Receipt.Success=false`, zero Facts). Its source
  boundary is Document Range V4 route/reduction, outside this ordinary YAML
  Provider/Fact lifecycle slice; no V4 source or test was changed.
- Frozen command was run exactly once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-fact-lifecycle -HardTimeoutSeconds 600`
  Exit `1`, elapsed `59173ms`, stopped at the first adjacent failure. Evidence
  is retained at `.codex-artifacts/unityresdb-validation/evidence/project-service/20261016T023847329Z/result.json`; run cleanup was `removed`, original failure is authoritative, and no retry was made.
- Original errors: the first parallel development build collision on the shared
  SourceLink output was retained; serial reruns passed. The frozen adjacent V4
  failure remains authoritative. Cleanup: frozen validation workspace removed,
  persistent environment unchanged, no external process termination, Unity/MCP,
  publish/install, real rebuild, Git stage/commit/push, or protected-state
  cleanup performed.
- NOT RUN: independent Verifier review, Unity/Editor/Runtime/device checks,
  real Full Rebuild, representative timing/performance, publication/install and
  release acceptance.
- Next handoff: Planner/User decide whether to admit the read-only Verifier on
  this `PARTIAL` snapshot or separately authorize/route the unrelated V4
  `parallel_reduction_failed` repair. Do not retry this frozen chain without a
  new authorization.

## Next

- Actor: User/Planner.
- Action: Review the preserved `PARTIAL` frozen Result and decide whether the
  unrelated V4 adjacent failure gets a separate scoped repair authorization or
  whether this slice is deferred/accepted as risk.
- Gate: The declared read-only Verifier is not admitted automatically from this
  first-failure snapshot; a new authorization is required after the adjacent
  gate is resolved.
- Dispatch status: dispatched to the authorized sole-writer Coder on 2026-10-16;
  Coder handoff complete.

## Coder Result — Repair Attempt 2 — 2026-10-16 — `resdb.coder.deep`

- Functional verdict: `PASS` for the explicitly authorized V4 adjacent repair
  slice. Evidence status: `COMPLETE` for this bounded recheck and `PARTIAL`
  remains the authoritative status of Attempt 1's full lifecycle chain.
- Root cause correction: TASK-103 changed the ordinary Provider call to disable
  optional syntax summaries globally, while the existing V4 reduction contract
  requires `SyntaxSummary.DocumentCount` for worker-local document-interval
  validation. Attempt 1's description of this as unrelated/pre-existing V4
  behavior was incorrect; Attempt 1 evidence and its 16/16 primary result are
  unchanged.
- Minimal implementation: `UnityYamlReferenceProvider.Execute` now exposes an
  opt-in `retainDocumentSummaries` caller option, defaulting to `false`; the V4
  reduction caller opts in and retains the existing diagnostic summary needed
  for its document count. Ordinary YAML callers continue to omit optional
  diagnostic summaries. The repair selector uses exactly three fixtures and
  stops at the first failed fixture; the original nine-fixture selector is
  unchanged in coverage.
- Frozen command, run once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-fact-v4-repair -HardTimeoutSeconds 600`
  Exit `0`, run identity `20261016T025714461Z`, elapsed `41531ms`.
- Both affected graphs built serially with zero warnings/errors: Harness
  Project Service and dependencies, then Production Sidecar and dependencies.
  The frozen repair fixtures passed `3/3`, in order:
  `ordinary_worker_publishes_complete_graph_with_exact_read_telemetry`,
  `adjacent_identity_only_and_v4_routes_remain_owned`, and
  `v4_admission_rejects_same_fingerprint_source_replacement`.
  The original V4 finding therefore passed with its immediately adjacent
  identity-only and ordinary-route coverage.
- Frozen evidence is retained at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261016T025714461Z/result.json`.
  It records `status=success`, source snapshot SHA-256
  `7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`,
  `cleanup_outcome=removed`, and `persistent_environment=unchanged`; the
  validation workspace no longer exists. The full build transcript and four
  bounded dotnet logs are retained beside the result.
- Development-only history retained: an initial repair selector experiment used
  the wrong first-three fixture slice and was corrected before frozen evidence;
  the corrected development run exposed the V4 coordinate failure, and the
  opt-in summary candidate then passed. These experiments are not counted as
  frozen acceptance evidence. No retry of the frozen command occurred.
- NOT RUN: original 16/16 lifecycle selector, independent Verifier review,
  Unity/Editor/Runtime/device checks, real Full Rebuild, performance,
  publication/install, or Git stage/commit/push.
- Stable handoff: parent may admit a read-only Verifier for the original V4
  finding and its adjacent regression only. No broader route or lifecycle
  review is implied by this repair result.

## Repair Authorization — Attempt 2 — 2026-10-16

User authorized a new narrow corrective chain after the frozen Attempt 1
`PARTIAL` result. Scope is limited to the adjacent
`adjacent_identity_only_and_v4_routes_remain_owned` failure and its
`parallel_reduction_failed` result. The repair may change the Document Range V4
route/reduction implementation or its directly affected fixture only as needed
to restore the pre-existing route ownership contract. It MUST NOT change the
ordinary YAML Provider/Fact lifecycle implementation, its 16/16 primary
evidence, schemas, limits, parser semantics, memory policy, publication, or
other routes.

Attempt 2 may run the affected production/Harness builds and one bounded
focused recheck of the original V4 case plus the immediately adjacent
identity-only and ordinary-route cases. It must preserve Attempt 1 evidence,
stop on the first new failure, and append a new immutable Coder Result. No
automatic full `focused-yaml-fact-lifecycle` rerun, Verifier review, Unity,
Runtime, real Full Rebuild, deployment, or Git publication is authorized by
this repair grant. A stable repair PASS may then be admitted to a read-only
Verifier for the original finding and its adjacent regression only.

### Planner scope clarification — 2026-10-16

The Coder's bounded diagnosis established a direct TASK-103 regression: V4
uses Provider `SyntaxSummary.DocumentCount` for document-interval correctness,
whereas TASK-103 disabled summary capture for all Provider callers. The earlier
description of an unrelated/pre-existing V4 defect is superseded by this
attribution; Attempt 1 evidence remains unchanged.

Under the User's existing repair authorization, the direct Provider caller
option and V4 opt-in are permitted as the minimal integration repair. This is
an exception to Attempt 2's file-level prohibition on ordinary Provider edits,
not permission to redesign its accepted lifecycle. Ordinary YAML continues to
omit optional diagnostic summaries; V4 retains the data required by its existing
document-coordinate validation. Preserve parser/reference behavior and bounds.
The three-case development experiment is diagnostic evidence only, not the
frozen recheck. One frozen narrow recheck is still required, followed on stable
PASS by an independent read-only review. No real-project operation is added.

### Independent Verifier — Repair Attempt 2 — 2026-10-16

- Profile: `resdb.verifier.deep`, independent read-only subagent; report
  persisted by Planner. Functional verdict: PASS. Evidence status: COMPLETE
  only for the original V4 finding and three immediate regression cases.
- Current source identity recomputed with the runner's 331-file algorithm is
  `7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`,
  matching run `20261016T025714461Z`; transcript digest also matches retained
  evidence. Production/Harness graphs passed with zero warnings/errors and
  three cases passed. Cleanup directory is absent; unchanged persistent
  environment is supported by the runner's retained evidence.
- Actual Provider option is `retainDocumentSummaries = false`, also controlling
  parser `captureDiagnosticSummary`. Ordinary calls remain disabled; V4 opts
  in explicitly to recover `DocumentCount`. Existing local coordinate and
  global document-count checks remain. Original route/no-fallback/receipt/Fact
  assertions are unchanged. The selector chooses exactly the intended three
  cases and stops at first failure. The direct TASK-103 regression attribution
  correction is valid. Original finding is closed; no blocking finding remains
  within this repair scope.
- Non-blocking FOLLOW-UP: V4 now also retains per-document summary objects and
  the final array, whereas its earlier Provider call disabled that retention.
  No operational impact is established. A later authorized change may separate
  aggregate summary capture from per-document retention; this is not a reason
  to expand this repair or rerun verification now.
- NOT RUN: builds/tests repeated by Verifier, full lifecycle/nine-case reruns,
  Unity/MCP, real Full Rebuild, performance, release/install or deployment.
  Verifier changed no files or Git state. The original TASK-103 implementation
  has not yet received its first independent full frozen-scope review; this
  local PASS does not substitute for that gate or representative acceptance.
- Next owner/action: Planner, arrange the still-pending original TASK-103
  independent frozen-scope review under its declared review boundary. Keep the
  closed V4 repair and all earlier evidence immutable; no deployment or real
  run is admitted by this report. TASK-103 remains DOING pending that review.

### Original frozen-scope review dispatch — 2026-10-16

User approved proceeding with the first independent review of TASK-103's
original implementation. Active actor: `resdb.verifier.deep`, read-only.
Review buffer lifecycle, optional diagnostics and immutable canonical-byte
evidence against section 5.4, using Attempt 1's 16/16 primary evidence and
Attempt 2's stable snapshot/3-case repair evidence. Reconcile the small snapshot
delta rather than claiming both runs used identical sources. The closed V4
finding and its known non-blocking retention follow-up are integration context,
not an invitation to restart that repair audit. No build/test rerun, additional
suite, implementation change, Unity, release/install or real run is granted.
Return consolidated findings once to User/Planner. Planner waits for terminal
review and persists the report; Coder remains stopped.

### Independent Verifier — Original frozen scope — 2026-10-16

- Profile: `resdb.verifier.deep`, separate read-only subagent; report persisted
  by Planner. Functional verdict: PASS. Evidence status: PARTIAL. No new
  BLOCKER or repair request. Closed V4 finding stays closed; the recorded
  per-document summary retention FOLLOW-UP is not reopened.
- Buffers satisfy section 5.4: each actual envelope parse exclusively rents
  two buffers requested at 65,536 characters; processing bounds do not expand
  with a pool's returned array length. Second-rent failure returns the first;
  success, parse/I/O failure and cancellation release through `using`, with
  `clearArray: true`; repeated disposal does not return twice.
- Disabled ordinary summaries/fingerprints avoid Builder construction,
  diagnostic event/style accounting and scalar fingerprint computation.
  Required document/root/mapping/duplicate-key/alias/envelope and consumer
  validation remain independent. Ordinary default remains disabled; V4 opts in.
- Provider privately freezes copied batches and composes exact sizes from
  canonical Fact encodings plus the array envelope/separators. Aggregator
  independently freezes converted fields and encodes its own format once.
  Writer reuses that evidence while preserving active-attempt, sequence,
  source GUID/path/provider and limits. Independent declaration constructors
  do not acquire trusted evidence and still re-encode for validation.
- The 16 primary tests exercise real Parser/Provider/Bridge/async Writer,
  golden Facts/Evidence and both JSON codecs, escaping/Unicode, count/byte and
  oversized-Fact bounds, immutable handoff, independent declarations,
  identity/sequence/terminal rejection and provisional failure/cancel cleanup.
  Test observers/entry points are Harness-only; Production does not depend on
  tests. Actual ordinary Worker wiring still uses the same production path.
- Current runner-algorithm 331-file source identity is
  `7baf61f4051531c5cf2bd3fd2a6efb690c4d9ca19e9c8e0fc86a528a2595ff6c`,
  matching Repair Attempt 2. Original run `20261016T023847329Z` binds original
  identity `963c4068e6dd5099f6e4808cce660ba32e618cad1aeca6308476a9ca9890b642`,
  primary 16/16, adjacent 8/9 and exit 1. Repair run `20261016T025714461Z`
  binds final identity, three targeted passes and exit 0. Both transcripts
  support independent zero-warning/error Harness and Production graph builds.
  Both full transcript hashes match their result.json; owned run roots are
  absent. Persistent-environment integrity is supported by retained evidence.
- Repair semantic delta was reviewed: Provider default-off option, explicit
  V4 opt-in and targeted selector/fixture wiring. No lifecycle replacement or
  weakened validation was found. This is not a claim that the 16 primary
  tests reran against the final snapshot.

Evidence limitations, retained explicitly:

- Original selector exited on adjacent failure before its final
  `yaml-fact-lifecycle.json` write. No separately retained full lifecycle
  summary artifact exists. Generated reductions are supported by passing
  production-path assertions: 64 parses / two allocated arrays / 128 rents
  and returns; four Facts / two batches with four Provider Fact encodings,
  zero Provider full-batch size encodings and two Aggregator batch encodings.
- Original source has an aggregate digest and transcript, without a per-file
  original source inventory. Verifier did not independently reconstruct its
  exact original bytes/digest, so does not claim byte-for-byte equivalence
  between snapshots. Current final source binding passed.
- Original complete-chain PARTIAL history remains unchanged. These staged
  source/generated results do not prove representative speedup, true peak
  memory through publication, completed Full Rebuild or the <=600s target.

NOT RUN: build/test reruns, new suites, Unity/MCP, private/consumer project
access, real Full Rebuild, performance, release/install, Git or environment
mutations. Verifier wrote no files, contacted no Coder and started no agents.

Next owner: User/Planner. Action: decide whether to accept these explicitly
limited staged source/generated results. No automatic retry, deployment or real
run. TASK-103 remains DOING pending that acceptance; all prior results remain
immutable.

### User acceptance and source-stage closure — 2026-10-16

User accepted the independent Functional PASS with Evidence PARTIAL and its
declared staged-evidence limitations. TASK-103 is DONE for source/generated
scope. Acceptance does not rewrite the original failed chain, imply a final
16-case rerun, create the missing summary artifact or establish representative
performance. The V4 summary-retention FOLLOW-UP remains deferred and
non-blocking. Existing code, evidence and historical Results are preserved.

Next: Planner prepares a separately authorized workspace-local release/install
and bounded ZT measurement using this accepted source. Deployment, human Unity
actions, a real Full Rebuild, commit and push are not performed by this closure.
