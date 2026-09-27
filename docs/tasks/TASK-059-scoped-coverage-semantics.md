# TASK-059: Scoped Full Rebuild coverage semantics

## Status

DONE

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Active actor: `none`
- Active writer: `none`
- Execution mode: formal session, serial Coder -> Verifier
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`

## Objective

Close the product-semantics conflict between Full Rebuild v1's explicit
large-YAML deferral and the published generation/result/query contracts. A
successful Full Rebuild v1 is complete for its versioned, enabled coverage
policy, not a claim that deferred large YAML outgoing relations were parsed.
Do not publish a candidate that downstream result validation rejects or that
query clients interpret as globally complete without the policy boundary.

## Frozen decision

- The single user-facing command remains `full_rebuild_v1`. Forensic Capture is
  not a prerequisite or fallback; large YAML is not parsed in this version.
- The new policy identity is `full_rebuild_coverage_v1`. Under that policy,
  `valid_complete` means every enabled provider and required source-epoch,
  identity, graph, integrity and publication check completed. A large YAML
  resource can have `completeness=unknown` with the exact versioned reason
  `large_yaml_policy_disabled` without changing that policy-scoped candidate
  status to `valid_degraded`.
- Deferral is allowed only for positively classified large YAML under this
  policy. Failed ordinary YAML, missing required identity, drift, unsupported
  policy, or unrelated incomplete inputs must not be laundered into
  `valid_complete`.
- Search may return the deferred resource identity. Dependencies/References
  and any other query affected by deferred outgoing relations must expose
  incomplete analysis and the reason; unaffected queries may report complete
  only when their required provider coverage is proven.
- Existing `external-source-coverage-v1` generations and their candidate
  status meaning remain read-only compatible and must not be reinterpreted.
  Introduce a distinct versioned coverage/schema and generation/result policy
  binding for the new meaning. Never mix old and new coverage semantics in one
  candidate or incremental generation; the first new-policy generation is a
  full candidate with an atomic active switch.
- Do not add a second product route, change the meaning of legacy
  `valid_degraded` receipts, relabel immutable evidence, or use a global
  `candidate_status == valid_complete` shortcut as query-level completeness.

## Scope

- Versioned coverage policy identity across Full Rebuild handoff, production
  route, Aggregator candidate, generation descriptor, terminal result and
  read-only query boundary.
- Strict validation and migration/compatibility readers for old and new
  generation coverage semantics.
- Per-resource deferred coverage, provider/generation status computation and
  query-level completeness for Search, Dependencies and References.
- Generated, deterministic end-to-end fixtures using actual production route,
  candidate publication and query APIs; focused adjacent regression only.
- Contract documentation for the new semantics and explicit compatibility
  boundary, without rewriting immutable prior task Results.

## Constraints

- Preserve the prior active generation on any failure and do not expose
  provisional Facts. Existing source-epoch, Watcher, capacity, cancellation,
  ownership, SQLite integrity and atomic-publication rules remain unchanged.
- Prove the same canonical coverage policy from request/handoff through
  candidate, published generation and query response. Missing, unknown or
  conflicting policy identity fails closed.
- Old readers must not silently treat a new policy-scoped `valid_complete` as
  old all-provider completeness. Old generations remain readable under their
  original schema; unknown new schema/policy combinations are rejected.
- Do not alter legacy large-YAML v4 behavior or ordinary YAML route semantics.
- Keep generated evidence bounded and project-owned. Do not read private or
  representative resources, deploy Runtime, start Unity/MCP, or run Full
  Rebuild operationally.
- Preserve unrelated dirty/protected files. Do not query AIServer Memory/Wiki,
  stage, commit or push.
- Coder is the sole source writer. Verifier waits for a stable Coder Result and
  remains strictly read-only; it reports findings once to User/Planner.

## Non-goals

- Large-YAML parsing, v4 activation or a second Fast/Legacy user entry.
- Forensic Dataset capture, representative projection or performance claims.
- Runtime deployment, FixtureProject execution, Unity Test Runner, full
  regression, or representative-project Full Rebuild.
- Changing the meaning of historical `valid_complete`/`valid_degraded`
  generations in place.

## Acceptance criteria

- [ ] A new versioned policy/schema binding is present and strict from
      `full_rebuild_v1` admission to the published generation and result.
- [ ] Mixed generated input with ordinary YAML, code/opaque and deferred large
      YAML publishes one policy-scoped `valid_complete` generation. The large
      YAML record remains explicitly unknown/deferred, with no fabricated
      outgoing edges or v4 parse.
- [ ] A non-deferred failure cannot become policy-scoped `valid_complete`.
      Drift, cancellation, malformed/unknown policy and publication failure
      preserve the prior active generation and owned cleanup boundaries.
- [ ] Fixed golden queries check Search, Dependencies and References against
      expected nodes/edges and query-level completeness. At least one query
      affected by deferred large YAML is incomplete with the exact reason;
      one unaffected query is complete when its inputs are proven.
- [ ] Old coverage-v1 generation remains readable with unchanged meaning;
      mixed/unknown old-new policy combinations fail closed.
- [ ] Result, receipt, generation descriptor, SQLite metadata and active
      pointer agree after publication, including policy identity and digest.

## Verification

- Exact focused entry: `Run-Contract-Tests.ps1 -Selector focused-full-rebuild-v1
  -HardTimeoutSeconds 600`, including the new production/query fixtures.
- At most one directly affected adjacent suite selected and named by Coder
  before the first run. No full regression by default.
- One pinned locked restore, one serial Release/win-x64 `--no-restore` build,
  then one focused selector run if build succeeds. Stop at the first failure;
  preserve original errors and immutable attempt evidence. A new attempt
  requires a new User/Planner decision.
- Generated evidence must disclose exact source snapshot, changed files,
  fixture counts, old/new compatibility checks, cleanup and NOT RUN scope.

## Gate classification

- Functional hard gates: policy identity, scoped candidate status, deferred
  query correctness, old-generation compatibility, fail-closed behavior and
  publication atomicity.
- External prerequisites: none for generated work; Unity/Runtime and private
  resource gates remain separate under TASK-058.
- Evidence status: operational Full Rebuild and `<=600s` representative
  performance remain `DEFERRED`.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`

## Result

Coder appends an immutable Result with changed files, exact commands and exit
codes, fixture counts, original errors, policy/schema identities and remaining
risks. Verifier performs one frozen-scope read-only review and returns a
consolidated verdict for Planner to append. Neither focused PASS nor this
task alone closes TASK-058's operational and performance gates.

## Next

- Actor: `resdb.coder.deep`
- Action: implement the frozen scoped-coverage semantics and generated focused
  evidence, then provide a stable Coder Result for serial Verifier review.
- Gate: no Unity/MCP, Runtime deployment, FixtureProject or representative
  operation is authorized by this task.
- Dispatch status: `authorized`

## Coder Result - 2026-09-25 attempt 1

- Status: `COMPLETE` for the frozen generated/focused scope; Verifier review and
  operational acceptance remain open. This is the same Coder attempt, not a
  second validation run.
- Source identity: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, unstaged working-tree
  snapshot. The validation toolchain source SHA-256 was
  `080c89a7e516d9a6250afe8d789fd34ab4d667af6a2c3a61e44450095d281bc8`
  before and after the run. The Editor control source SHA-256 was
  `7723d59dd3fa5e8f388533474e8db98fa00b408d3d7568f66f6b5944b06e2b11`;
  this contract document SHA-256 before this Result was
  `9c3e1c4714b67c0ac85144869cc4fee7ab0c6b1e45581cf11845b90b9b9c1e1e`.
  Nine locked files retained combined digest
  `7b1a3e24e24f2939c6c792f12934f9e9dd0280d8110876f658f308ea88388dba`.
  The toolchain digest also includes preserved earlier dirty source work;
  Editor and document hashes complete the TASK-059 source binding.
- TASK-059 changed files (relative to the checkout):
  - `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ImmutableGenerationPublisher.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalGenerationQuerySession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalProjectQueryManager.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV1ContractTests.cs` (new)
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProductionRoutes.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs`
  - `docs/contracts/fast-full-rebuild-v1.md`
  - This task card, Result append only.
- Contract identities: canonical request `full_rebuild_v1` selects
  `full_rebuild_coverage_v1`, handoff v2, Source Epoch receipt v2, terminal
  result v2, SQLite staging v6, generation manifest/active v2, and query v2.
  The old request and coverage-v1 generation/control/query identities remain
  separate. Scoped `valid_complete` permits only a positively classified
  deferred large YAML attempt with `large_yaml_policy_disabled`, unknown
  outgoing coverage and zero YAML Facts. Search/Get identity is complete;
  Dependencies and References report affected graph incompleteness.
- Verification: PowerShell runner AST parse `0`; scoped `git diff --check`
  `0`. One command, `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600`, exit `0`:
  pinned `--locked-mode` restore `0`; serial Release/win-x64
  `--no-restore` build `0`, zero warnings/errors; focused selector `2/2`.
  Its first fixture covers canonical claim/lifecycle/timing identity. Its
  second uses production routes, SQLite publication and query APIs for mixed
  generated resources, scoped receipt/result, affected/unaffected queries,
  old v1 reading, unknown/mixed policy, ordinary failure, publication
  failure, cancellation, drift and owned cleanup. No adjacent selector was
  selected or run.
- Canonical bounded evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260925T154715423Z/result.json`
  records `status=success`, `original_error=none`, source digest above,
  `retained_log_tail=Focused Full Rebuild v1 fixtures: 2/2`, and
  `cleanup_outcome=removed`. One earlier read-only metadata command returned
  exit `1` after emitting valid hashes because its PowerShell property-count
  expression was invalid; the corrected read-only digest command returned
  `0` before the validation chain. It was not a restore/build/test failure.
- NOT RUN: second restore/build or adjacent selector, full regression,
  Unity/MCP, Runtime deployment, FixtureProject or representative/private
  resources, operational Full Rebuild, performance matrix, AIServer
  Memory/Wiki, Git stage/commit/push. Existing protected local state and
  earlier dirty task work were not cleaned or staged.
- Remaining risk: the focused old-generation fixture exercises coverage-v1
  through a v5 generation; historical v4 reading remains source-checked but
  was not separately executed here. Operational and `<=600s` representative
  gates remain deferred under TASK-058. This focused result is not release
  acceptance.
- Next actor: Planner. Next action: review this stable dirty source snapshot
  and route one frozen-scope, read-only Verifier review if admitted. No direct
  Coder-to-Verifier dispatch was made.

## Verifier Result - Attempt 1 - 2026-09-25

- Verdict: `FAIL`. Source snapshot and Editor control digest match the Coder
  Result. Bounded evidence reports success, focused 2/2 and owned cleanup
  removed. Restore/build and lock preservation remain Coder-reported; Verifier
  did not rerun them.
- P1: the Service emits scoped query v2, but the Unity Editor query reader
  accepts exact v1 members and applies the legacy candidate-status completeness
  rule. New-generation Search/Get/Dependencies/References cannot pass this
  client boundary and may return `query_failed`.
- P1: a source with missing required meta is classified `MissingMeta` but
  skipped by the production Source Epoch session. Candidate completion counts
  only indexed records; the omitted input can therefore escape validation and
  leave a scoped `valid_complete` candidate.
- Focused Service-only query fixtures do not cover the Editor reader; the
  malformed ordinary-YAML fixture does not cover missing-meta inputs.
- NOT RUN: validation reruns, adjacent/full suites, Unity/MCP, Runtime,
  private/representative resources, operational Full Rebuild or performance.
  No source, evidence or Git mutation by Verifier. TASK-058 remains open.

## Planner decision and Attempt 2 authorization - 2026-09-26

User approved one consolidated repair of the two frozen findings. This is an
end-to-end completion of the existing scoped-coverage contract, not a relaxation
of validation or a new product route. Preserve Attempt 1 Result and FAIL.

- The Editor must dispatch explicitly between query v1 and v2 readers. Keep
  v1 member sets and completeness semantics unchanged. For v2, validate the
  policy/schema binding and per-result/query completeness under
  `full_rebuild_coverage_v1`; do not infer global graph completeness from
  `candidate_status=valid_complete`. Unknown or mixed versions fail closed.
- An in-scope source missing required meta/identity must fail this Full Rebuild,
  preserve the previous active generation and perform owned cleanup. It is
  neither excluded nor an allowed large-YAML deferral. Do not fabricate GUIDs,
  generate meta, or silently shrink the required input catalog.
- Allowed changes: the Editor query reader and directly necessary DTO/report
  consumers; production Source Epoch input/admission and candidate completion
  boundaries needed to enforce missing-identity failure; directly affected
  deterministic fixtures and contract clarification. Preserve unrelated work.
- Add generated coverage exercising the actual Editor response-reader path
  for v1/v2 and affected/unaffected query completeness, plus missing-meta input
  through production admission/session with no publication and prior-active
  preservation. Do not replace these with Service-only assertions or weaken
  existing assertions. If executing the Editor reader requires an unavailable
  Unity prerequisite, report that verification gap rather than substituting
  a copied test reader or starting Unity.
- Validation budget: one run of `Run-Contract-Tests.ps1 -Selector
  focused-full-rebuild-v1 -HardTimeoutSeconds 600`, containing one pinned locked
  restore, one serial Release/win-x64 `--no-restore` build and one focused
  selector. Total budget 600 seconds; first failure stops as `PARTIAL`, with
  original error and immutable evidence. No retry or Attempt 3 is authorized.
  A directly affected adjacent suite, if required, must be named before running
  and fit the same budget; otherwise record NOT RUN.
- A stable successful Coder Result may proceed to the declared serial,
  read-only Verifier finding-only recheck without another approval. Recheck
  only these two findings and immediate compatibility/publication regressions.
  Any further finding or design conflict returns to User/Planner; do not
  dispatch another repair automatically.
- Forbidden: Unity/MCP, Runtime deployment, FixtureProject/representative
  resources, operational Full Rebuild, performance/full regression,
  AIServer Memory/Wiki, protected-state cleanup, stage/commit/push.
- Next handoff: owner `resdb.coder.deep`; action `Attempt 2 consolidated
  repair and bounded evidence`; gate `frozen scope and stable Result`;
  dispatch status `authorized`.

## Coder Result - Attempt 2 - 2026-09-26

- Status: `PARTIAL` solely because the actual Editor EditMode response-reader
  fixture cannot be executed under this task's no-Unity boundary. The
  authorized .NET focused chain passed; Attempt 1 Result and Verifier `FAIL`
  above remain unchanged. No further run or repair attempt was made.
- Source binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, unstaged dirty snapshot;
  staged paths `0`. Project Service validation source SHA-256 before and after
  the sole chain:
  `bf7c1e2d498d303a6c3895533997c4becd246fbfe0d982276140c9cd0eb5d8ec`.
  Actual Editor reader SHA-256:
  `937dc5ed4b16feb1763e28501704793f93132f70d1e31fbd3def60cd356ad540`;
  its EditMode fixture SHA-256:
  `3ab30021198b4f47ef4585b932c6938a204ebf21faf851236f2a7c1c42774727`;
  contract document SHA-256 before this Result:
  `3c4a80f05f57fafd1dd3b611d58a98b634cbc181a70ef5b315d0e935296c103a`.
  Nine lock files retained combined digest
  `7b1a3e24e24f2939c6c792f12934f9e9dd0280d8110876f658f308ea88388dba`.
- Changed files in this attempt:
  `Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryRun.cs`,
  `Packages/com.rice.unity-resdb/Tests/Editor/ExternalQueryClientTests.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalProjectQueryManager.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV1ContractTests.cs`,
  `docs/contracts/fast-full-rebuild-v1.md`, and this append-only task Result.
  Earlier dirty task work and protected local state were not modified for this
  repair, staged, or cleaned.
- Finding repairs: the actual Editor response parser now dispatches strict v1
  versus `full_rebuild_coverage_v1` query v2; v1 exact members and global
  completeness rule remain intact. V2 validates policy, candidate status,
  per-member completeness and exact deferred reason. The Editor report exposes
  policy and per-member completeness. A v2 graph-root error now carries the
  required v2 member shape. Scoped production Source Epoch session rejects an
  in-scope `MissingMeta` record during initial candidate construction or
  dirty-path dispatch, rather than shrinking the required catalog. No GUID or
  deferred classification is fabricated.
- Deterministic fixtures: the new EditMode test calls the production Editor
  wire response parser for v1 and v2 Search, Get, Dependencies, References,
  affected/unaffected per-member completeness and mixed/unknown policy
  rejection. It is source-present but `NOT RUN` because Unity is forbidden.
  The existing `focused-full-rebuild-v1` production fixture now also creates
  a source without `.meta`, observes real Manifest/session admission, and
  asserts failed terminal, no receipt/publication, previous active unchanged,
  aborted/disposed session and owned candidate cleanup.
- Checks: focused path `git diff --check` exit `0`; PowerShell runner AST parse
  exit `0`. The sole validation command was `pwsh -NoLogo -NoProfile
  -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-full-rebuild-v1 -HardTimeoutSeconds 600`, exit `0`:
  pinned locked restore `0`, serial Release/win-x64 `--no-restore` build `0`
  with zero warnings/errors, focused selector `2/2`. No adjacent selector was
  selected or run. Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260926T101910117Z/result.json`;
  `status=success`, `original_error=none`, `cleanup_outcome=removed`,
  `elapsed_milliseconds=20570`. This evidence does not compile or execute
  Unity Editor source.
- Original errors: none from the one authorized chain. The remaining gap is
  `NOT RUN`, not a passing Editor test. No copied reader or substitute was
  introduced. Also `NOT RUN`: Unity/MCP, Runtime deployment, FixtureProject,
  representative/private resources, operational Full Rebuild, performance,
  full regression, AIServer Memory/Wiki, Git stage/commit/push.
- Residual risk: Editor v2 parser and the new actual-reader EditMode fixture
  have source-level review and path-local diff checks only, not Editor compile
  or execution evidence. The .NET focused pass closes the production
  missing-meta behavior within generated scope, not an operational run.
- Next handoff: owner `User/Planner`; action `review the stable dirty snapshot
  and decide how to satisfy the unauthorized Editor execution gate before
  acceptance or finding-only Verifier disposition`; gate `no automatic new
  attempt, no Unity under this task`; dispatch status `not dispatched`.

## Planner Handoff - 2026-09-26

- Attempt 2 remains `PARTIAL`: production missing-meta behavior passed the
  bounded generated chain, but the actual Unity Editor v1/v2 response-reader
  fixture was intentionally not compiled or executed under this task's
  no-Unity boundary.
- User authorized an independent narrow Editor gate in
  `TASK-060-editor-query-reader-gate.md`. TASK-059 is not closed until that
  gate has a PASS, or the User explicitly accepts its risk/deferred status.

## Planner Handoff - TASK-060 closure - 2026-09-26

- TASK-060 closed `PASS_WITH_FOLLOW_UP`: one actual Editor response-reader
  EditMode fixture passed `1/1` in the exact FixtureProject; pre/post Console
  Error `0/0`, post Warning `0`, owned test parent empty. Reader and fixture
  hashes matched this Attempt 2 Result. No standalone fresh compile receipt;
  that is an evidence follow-up, not a blocker for the reader gate.
- The remaining TASK-059 action is one read-only finding-only recheck of the
  Attempt 1 missing-meta P1 against Attempt 2 production code, focused result
  and immediate publication/old-active regression. Do not rerun tests, expand
  review, or start Unity/Runtime/Full Rebuild. The Editor finding is closed by
  TASK-060 and must not be reopened absent contradictory evidence.
- Next handoff: owner `resdb.verifier.deep`; action `missing-meta finding-only
  recheck and final TASK-059 verdict`; gate `stable Attempt 2 source/evidence`;
  dispatch status `authorized`.

## Verifier Result - Attempt 2 finding-only recheck - 2026-09-26

- Verdict: `PASS_WITH_FOLLOW_UP` for the original missing-meta P1 and its
  immediate publication/prior-active regression scope. The separate Editor
  v1/v2 reader P1 remains closed by TASK-060's actual EditMode `1/1` result.
- Scoped production admission calls `RequireCompleteSourcePair` in initial
  manifest and dirty-path dispatch. Under `full_rebuild_coverage_v1`, an
  in-scope `MissingMeta` fails with `source_epoch_required_meta_missing`
  before the required catalog can silently shrink.
- The deterministic focused fixture covers failed terminal outcome, no
  receipt/publication, unchanged previous active generation, aborted/disposed
  session and owned candidate cleanup. Coder's sole chain passed `2/2`.
- Evidence binding: branch `codex/resdb-development`, HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`, Project Service source
  snapshot `bf7c1e2d498d303a6c3895533997c4becd246fbfe0d982276140c9cd0eb5d8ec`;
  canonical result `20260926T101910117Z/result.json` reports success,
  original error none and owned cleanup removed. Nine lock files retain their
  combined digest. Verifier did not rerun restore/build/selector.
- Evidence follow-up: no standalone fresh Editor compile receipt. TASK-060
  established a current usable loaded assembly and passed the exact reader
  fixture; this warning does not reopen either P1 or require another run now.
- NOT RUN by Verifier: restore/build/selector rerun, other suites, Unity/MCP
  rerun, Runtime deployment, operational Full Rebuild, real resources,
  performance/full regression. No source, task, evidence or Git mutation.

## Planner Closure - 2026-09-26

- Accept `PASS_WITH_FOLLOW_UP` and close TASK-059's generated scoped-coverage
  and Editor query compatibility scope. Preserve the standalone compile
  receipt as a later evidence follow-up, without a new immediate gate.
- This closure does not satisfy TASK-058's Runtime, FixtureProject,
  representative operational Full Rebuild or `<=600s` performance gates.
- Next actor: `User/Planner`. Next action: select a separately authorized
  TASK-058 operational admission stage; dispatch status `not_dispatched`.
