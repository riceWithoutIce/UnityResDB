# TASK-017: User-facing safety and tools

## Status

DONE

- Active actor: `Planner`
- Active writer: `none`
- Dispatch: Coder implementation and finding-only Verifier recheck are complete.
- Closure decision: `PASS`; the documentation contract is accepted and Stage B
  remains separately unauthorized.

- Parent task: `TASK-016`

## Execution Profiles

- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: this is a bounded contract and documentation slice; it does
  not authorize source-resource reads, Unity operation, or runtime implementation.

## Objective

Freeze a user-facing safety model and tool-surface contract before the
representative Stage B Dataset Manifest capture. Separate checks that must block
data-changing or publication operations from conditions that should remain
visible as incomplete coverage or diagnostics. Define the minimum user tools for
admission, operation control, coverage explanation, and performance analysis.

## Scope

- Add or update the generic contract documentation for:
  - hard safety gates, correctness gates, and diagnostic/performance conditions;
  - reference states and query-scoped completeness without unrelated global
    blocking;
  - Estimate/Admission, Operation Control, Coverage/Explain, Diagnostics, and
    explicit Repair/Rebuild responsibilities;
  - Stage B phase timing, target-versus-hard-stop semantics, and result states.
- Keep the Stage B top-level timing phases non-overlapping and exactly
  reconciled to capture wall time:
  `pre_inventory`, `stable_capture`, `post_inventory`,
  `identity_revalidation`, `manifest_finalize`, `atomic_publish`, and
  `owned_cleanup` when applicable.
- Define ownership and confirmation boundaries for Unity Window, Project
  Service, Query MCP, and local diagnostic reports.

## Constraints

- Documentation and contract changes only; do not modify Runtime, Service,
  Worker, Parser, Provider, Unity, MCP, or package source in this task.
- Do not enumerate or open any representative project resource or `.meta`
  content. Do not invoke `representative-prepare-manifest`, compose, preflight,
  indexing, or Full Rebuild.
- Preserve the existing separation between read-only Query MCP and explicit
  control operations. Query tools must not gain build, repair, refresh, or shell
  authority.
- Keep correctness and performance verdicts separate. A performance miss must
  not publish invalid data, and valid data must not be discarded solely because
  a target time was missed.
- Treat the proposed `<= 10 minute` performance objective and `60 minute`
  graceful-cancellation wall as explicit decisions to be recorded, not as
  implicit permission to run Stage B.
- Use generic library wording. Do not record consumer names, machine/user
  identity, absolute paths, endpoints, PIDs, hashes, or run-specific evidence.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not stage, commit, push, create a branch/worktree, or request a commit as a
  prerequisite.

## Non-goals

- Implementing the new tools or changing existing runtime behavior.
- Adding or relaxing supported reference formats, Provider coverage, or schema
  versions.
- Running Stage B, Stage C, a representative index, Unity/MCP checks, builds,
  or full regression.
- Choosing a Parser/Worker count, changing capacity, or tuning performance
  parameters.

## Acceptance Criteria

- [ ] Every current safety/correctness check is classified as a hard gate,
  visible incomplete state, or diagnostic-only condition, with its affected
  operation named.
- [ ] Reference and completeness rules explicitly prevent unrelated Provider or
  resource failures from blocking a query that is otherwise complete for its
  requested scope.
- [ ] The minimum user tool map names each operation's owner, read/write power,
  confirmation requirement, cancellation behavior, and stable failure result.
- [ ] Stage B timing defines the non-overlapping phases, monotonic clock,
  inclusive/exclusive rules, target result, hard-stop result, and cleanup
  result without double counting or mixing user wait time.
- [ ] The contract distinguishes `technical_pass`, `performance_target_missed`,
  `cancelled`, `blocked`, and `deferred` outcomes and defines the next bounded
  task for a performance miss.
- [ ] Documentation scans show generic wording and no consumer-specific or
  machine-specific disclosure; no source-resource operation was performed.

## Verification

- Exact checks: bounded Markdown structure/link review, targeted `rg` disclosure
  scan, and `git diff --check` for the changed documentation only.
- Expected duration: `<= 10 minutes`; notify the User before any longer check.
- Adjacent regression suite: none. Do not run Unity, build, runtime, or full
  regression tests.

## Result

Coder and Verifier append concise changed-file, contract-consistency, and
remaining-risk results here. No Stage B authorization is created by this task.

### Coder Result - 2026-09-07

- Verdict: `PASS`; the bounded contract/documentation slice is complete.
- Changed files:
  - `docs/contracts/user-facing-safety-and-tools-v1.md` adds the normative
    user-facing classification, ownership, confirmation, cancellation,
    query-scoped completeness, tool map, Stage B timing, and outcome model;
  - `docs/contracts/README.md` registers the new contract in the current
    source-index route; and
  - this task card records the immutable Coder result and Verifier handoff.
- Contract consistency: the new document composes the existing identity,
  source-reference, Window, Service, Worker, Query Manager, Dataset Manifest,
  and representative-entry contracts without changing their schemas or stable
  reason codes. Query MCP remains read-only; unrelated Provider failure cannot
  block an otherwise complete query member; Repair/Rebuild remains explicit,
  confirmed, and outside Query MCP authority.
- Stage B timing: the seven fixed top-level phases are ordered, mutually
  exclusive, monotonic, and exactly reconciled to capture wall time. User wait
  is excluded. The `<= 10 minute` target preserves technically valid late
  output as `performance_target_missed`; the `60 minute` wall requests graceful
  cancellation without granting force-kill or retry authority.
- Checks: bounded Markdown link review `PASS`; required term and phase-order
  checks `PASS`; targeted disclosure scan `PASS`; changed-document whitespace
  check `PASS` (only Git LF-to-CRLF notices); staging remained empty.
- Scope guard: no representative project resource or `.meta` was enumerated or
  opened; no prepare/compose/preflight, index, Full Rebuild, build, test,
  Unity/MCP, Runtime, Service, Worker, Parser, Provider, package, staging,
  commit, or push operation occurred. Original errors: none.
- Remaining risks: this task defines contracts only. Tool UI, result-envelope
  schema, phase receipt persistence, graceful-cancellation enforcement, and
  query-scoped completeness behavior still require separately scoped
  implementation and runtime verification. Stage B remains unauthorized.
- Next actor: `resdb.verifier.standard`.
- Next action: perform a read-only, bounded review of only this contract slice,
  its links/disclosure, and the TASK-017 acceptance criteria; do not expand into
  implementation or runtime testing.

## Next

- Actor: `resdb.verifier.standard`
- Action: independently verify the bounded contract/documentation slice and
  recheck only the `failed_preserved` finding and its adjacent outcome wording;
  do not reopen other accepted areas or run Stage B or any runtime operation.

### Verifier Result - 2026-09-07

- Verdict: `FAIL` for the frozen documentation contract. One outcome-model
  inconsistency remains; all other TASK-017 acceptance checks passed within the
  bounded review.
- Finding: the Repair/Rebuild tool row names `failed_preserved` as a stable
  failure result, while Section 11 requires exactly one of five top-level
  outcomes and does not include or define `failed_preserved`. This leaves the
  user-facing result envelope ambiguous and could create a sixth top-level
  outcome. Use `blocked` for an execution failure whose correctness or safe
  convergence is unproven, retaining prior-state preservation as bounded detail
  with the owning stable reason, or explicitly define `failed_preserved` as a
  non-outcome detail that cannot replace the five-value outcome field.
- Gate classification: `PASS` apart from the outcome inconsistency above. The
  contract separates `hard_gate`, `visible_incomplete`, and `diagnostic_only`
  conditions by affected operation, preserves stricter lower-level gates and
  stable reasons, and does not let a target-time miss alter correctness or
  publication validity.
- Reference and query completeness: `PASS`. All frozen reference states are
  retained distinctly. Completeness is computed per query member from only the
  Providers and sources capable of changing that answer; unrelated failures
  remain visible context without expanding the required-provider gate. Query
  MCP and Coverage/Explain remain read-only and cannot refresh, build, repair,
  start a service, change scope, or wait for a future generation.
- User tool map: `PASS` for owner, power, confirmation, and cancellation
  boundaries across Estimate/Admission, Operation Control, Coverage/Explain,
  Diagnostics, and Repair/Rebuild. Stable failure behavior is present for all
  five categories, subject to resolving the Repair/Rebuild outcome-name
  ambiguity above.
- Stage B timing: `PASS`. The seven required top-level phases appear exactly
  once in the fixed order, use one monotonic clock and half-open intervals,
  share boundary ticks without gaps or overlap, assign unentered phases zero,
  exclude pre-invocation user wait, and reconcile their checked sum exactly to
  `capture_wall_ticks`. The `<= 10 minute` target retains a valid late result as
  `performance_target_missed`; the `60 minute` wall requests graceful
  cancellation once, opens no new source stream, grants no force-kill or retry
  authority, and includes owned cleanup in wall time.
- Outcome model: `FAIL` only for the undefined `failed_preserved` relationship.
  The precedence and meanings of `technical_pass`,
  `performance_target_missed`, `cancelled`, `blocked`, and `deferred` are
  otherwise explicit, including the bounded phase-attribution next task after
  a performance miss.
- Documentation checks: all eight links in the new contract resolve; the README
  index link resolves; required classification, reference, tool, phase, timing,
  and outcome terms are present; the seven phase rows are ordered; the targeted
  disclosure scan found no machine-specific or consumer-specific disclosure.
  Changed-document whitespace checks reported no whitespace error; only the
  existing LF-to-CRLF working-copy warnings were emitted. Staging was empty.
- Original errors: none. The single finding is a normative vocabulary conflict,
  not a tool or runtime error.
- Not run: Unity/MCP, representative-resource or `.meta` enumeration/read,
  Stage B, prepare/compose/preflight, index, Full Rebuild, build, test, runtime,
  and full regression were all `NOT RUN` by scope. No source/configuration,
  staging, commit, push, branch, or worktree action was performed.
- Completed: bounded TASK-017 Verifier review and immutable result append.
- Next actor: `Planner`.
- Next action: dispatch one documentation-only correction that reconciles the
  Repair/Rebuild stable failure result with the five-value top-level outcome
  model, then request a narrow finding-only recheck. Stage B remains
  unauthorized.

### Coder Finding-only Correction Result - 2026-09-07

- Verdict: `PASS`; the single outcome-vocabulary finding is corrected without
  changing any other TASK-017 contract area.
- Correction: Repair/Rebuild execution failure now reports the existing
  top-level `blocked` outcome. `failed_preserved` is explicitly a stable
  non-outcome detail/reason beneath `blocked` when the prior valid state was
  retained, and it cannot populate or replace the five-value outcome field.
- Preserved semantics: Repair/Rebuild still preserves prior valid state, uses
  explicit confirmation, permits cooperative cancellation, removes only owned
  staging, and grants no automatic retry or fallback authority.
- Scope guard: no other tool authority, reference/query completeness rule,
  Stage B phase/timing rule, or top-level outcome meaning was changed. No
  Unity/MCP, representative-resource read, Stage B, build, test, index, Full
  Rebuild, staging, commit, or push operation occurred.
- Original editing error: the first patch used a mismatched task-card context
  string and was rejected atomically; it changed no file.
- Next actor: `resdb.verifier.standard`.
- Next action: recheck only the original `failed_preserved` finding and its
  immediately adjacent outcome wording; do not expand into a new audit.

### Verifier Finding-only Recheck - 2026-09-07

- Verdict: `PASS`; the original `failed_preserved` outcome-vocabulary finding
  is closed.
- Repair/Rebuild result: execution failure now uses the existing top-level
  `blocked` outcome. When prior valid state is retained, `failed_preserved` is
  explicitly a stable non-outcome detail/reason beneath `blocked` and cannot be
  used as a top-level result.
- Adjacent outcome model: `PASS`. Section 11 still requires exactly one
  top-level outcome, contains exactly five outcome rows (`technical_pass`,
  `performance_target_missed`, `cancelled`, `blocked`, and `deferred`), contains
  no `failed_preserved` outcome row, and explicitly forbids that detail from
  populating or replacing the top-level outcome field.
- Mechanical checks: outcome row count `5`; `failed_preserved` top-level row
  absent; relationship check `PASS`; changed-document whitespace checks found
  no whitespace error (only LF-to-CRLF working-copy warnings); staging empty.
- Original errors: none. The Coder-recorded first patch context mismatch was an
  atomic no-change editing error and does not affect the corrected snapshot.
- Not run: all previously accepted TASK-017 areas were not reopened. Unity/MCP,
  representative resources or `.meta`, Stage B, build, test, index, Full
  Rebuild, runtime, and full regression were `NOT RUN` by scope. No source,
  configuration, staging, commit, or push action was performed.
- Completed: original finding and immediately adjacent outcome text rechecked;
  finding closed.
- Next actor: `Planner`.
- Next action: accept TASK-017 as documentation-contract `PASS` and decide the
  next separately authorized task. This result does not authorize Stage B.

### Planner Closure - 2026-09-07

- Decision: `PASS`; TASK-017 is complete and its single Verifier finding is
  closed.
- Accepted scope: user-facing safety classification, query-scoped completeness,
  minimum tool ownership, and Stage B timing/outcome semantics only.
- Not authorized: Stage B capture, representative resource access, runtime
  implementation, Unity/MCP operation, build, index, test, commit, or push.
- Next actor: `User` and `Planner`.
- Next action: align the first separately bounded implementation task for Stage B
  observability before granting any representative capture authorization.
