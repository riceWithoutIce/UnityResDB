# TASK-300: ResdbTest resource-change maintenance

## Status

CODER_PASS / REVIEW_PENDING — 2026-11-10

- Parent task / authorized stage: TASK-299 / next local development slice

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: the slice is a bounded contract and fixture preparation task; no live Unity or consumer operation is required.

## Objective

Freeze and verify the first resource-change maintenance matrix for the supported
Formal Base types Material and Animation. A valid change must produce a new
complete generation with recalculated identity and coverage, while a failed or
in-flight change must preserve the last published generation and must not create
an orphaned or silently unmanaged record. This card prepares the local evidence
needed before any ResdbTest live maintenance attempt.

## Scope

- Primary implementation locations: existing TASK-189 refresh/maintenance
  controls, manifest preparation controls, formal Base query/storage controls,
  and this task card. Add a harness-only control only where the matrix below is
  not directly covered by existing controls.
- Protected objects and non-goals: all unrelated dirty source and historical
  task evidence; user-created ResdbTest, ZT, Unity, MCP, installed packages and
  runtime; production behavior unless a direct in-scope regression is found.

## Authorization envelope

- Authorization source: user agreed to continue the next development task after
  TASK-299 and the frozen TASK-300 objective.
- Inherited target, permitted effects and protected state: local source review,
  harness-only fixture generation, bounded offline checks and evidence under
  `.codex-artifacts`; no live consumer or Unity effects.
- Genuinely new effects or decision: none in this preparation slice.
- Autonomous work: matrix binding, test/fixture wiring, routine implementation
  corrections, focused offline checks and direct regression fixes.
- Necessary user interaction / decisive missing information: none.
- Escalation: any live ResdbTest effect not covered by existing authorization,
  release publication, change to contract meaning or protected state, or
  expansion beyond Material/Animation. A necessary direct regression fix within
  this objective follows the existing development grant.
- Live attempts, if applicable: none in this card.

## Constraints

- User hard limits: no additional run-count or elapsed-time limit was stated
  for this local development slice. Its preparation scope uses generated inputs
  only; real Unity/MCP/consumer effects are not part of this slice.
- Product correctness / ownership requirements: one published generation owns
  every in-scope resource; deleted/out-of-scope resources leave no orphaned
  active identity, while surviving unresolved source references remain recorded
  as facts/diagnostics according to the existing contract. Failed candidates,
  cancellation, source drift, duplicate GUID and publication faults fail closed.
- Adjustable AI execution plan: reuse existing TASK-189 A/C controls first;
  add only a narrow harness control if a required local matrix row lacks direct
  evidence. The two named focused selectors already contain the relevant drift,
  reader and callback-capture regressions; do not add other suites for counts.
- Coder is the sole writer when it participates. Verifier remains read-only.
  Unity and MCP boundary restrictions remain applicable.

## Non-goals

- Prefab, Scene or other resource types; recursive dependency graph;
  Enrichment; performance, scale, long-running stability or release acceptance.
- Automatic maintenance in a real consumer, ZT testing, package/runtime
  installation, or any real Unity/MCP call.
- Silent compatibility fallback, orphan retention, data-loss suppression or
  widening the supported source limits (128 resources, 1 MiB/source, 32 MiB
  total, parser concurrency 1, one worker).

## Acceptance Criteria

- [x] Freeze exact identity/hash/coverage outcomes for modifications to both
  types; representative Material addition, move, out-of-scope move and GUID
  replacement; and deletion of both types through an empty Base.
- [x] Verify the source-drift boundary by changing a source after manifest seal
  and before ordinary worker launch: reject the candidate and retain the last
  complete active generation. Actual parse-time concurrent mutation is a future
  live-matrix item and is not claimed by this preparation check.
- [x] Verify a query that spans a generation change remains bound to its opened
  generation and rejects stale cursor/continuation use with the existing error.
- [x] Verify empty Base after deleting the last supported resource is a valid
  complete generation with no orphaned rows.
- [x] Preserve the previous active generation for bad YAML, cancellation,
  input-limit, duplicate-GUID and publication-fault controls.
- [x] Produce bounded, source/build-bound evidence with no real-project
  operations and no production graph regression.

## Gate Classification

- Functional hard gates: identity/hash/coverage correctness, no orphaned active
  resources, generation/read consistency, fail-closed candidate publication and
  task-scoped focused checks.
- External prerequisites and scope: none for this local preparation slice.
- Evidence or operational warnings: local harness evidence is not ResdbTest,
  Unity callback, freshness, scale, performance or release evidence.
- Functional verdict: PASS (local preparation; independent review pending)
- Evidence status: COMPLETE for the stated generated-only checks

## Verification

- Exact checks (repository working directory):
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -ValidationRoot <repository>/.codex-artifacts/t300 -Selector
  focused-task189-formal-refresh -RunId t300-a2 -HardTimeoutSeconds 300`;
  same entry/root/budget with `-Selector focused-task189-maintenance -RunId
  t300-c1`. Run sequentially through the existing Harness and Production graphs.
- Preparation oracle: `python
  .codex-artifacts/task300-resource-change-maintenance/matrix-check.py freeze`;
  result check: same script with `check`. The source-authored matrix enumerates
  intended fixture text/hash and operations, independently of Provider output;
  epoch/generation are runtime-bound values, not predetermined UUIDs.
- Expected duration/resources: bounded by each selector's explicit runner
  timeout; outputs remain under the repository-local `.codex-artifacts` root.
- Adjacent regression suite: none beyond the six direct callback-capture and
  25 query controls already composed by the maintenance selector. Manifest
  preparation concurrency and separate storage selectors are not needed to
  repeat the drift/opened-reader checks already performed by refresh.
- Local checks: preserve first failures and use a new RunId for any correction;
  do not weaken assertions or rerun a stopped live attempt.
- Explicit user hard limits or operational attempt STOP/budgets: none newly
  stated; each local execution retains the selector's own operational bounds.
- Do not request a full repository or Unity regression.

## Result

### Stable Coder result — 2026-11-10

The parent authored the preliminary card and performed the first refresh run;
the TASK-300 Coder subagent then became sole writer for the final card and local
oracle/check artifacts. Execution used native parent model/reasoning inheritance
without override. Exact runtime model/reasoning metadata is not independently
exposed; no Profile-derived level is claimed.

Only this card and the task-owned ignored artifacts changed. No product, test
selector, package/runtime, workflow, consumer or historical task source changed.
No new harness control was needed: existing refresh and maintenance controls
directly cover the local preparation acceptance. No Unity/MCP connection or
real-consumer file read/write was performed.

| Matrix row | Exact expected outcome / executed evidence |
|---|---|
| Material modify | `a.mat` retains GUID `a` repeated 32; reference target `b` to `c` (each repeated 32); source hash changes despite equal length/mtime. Stage 02 replaces the complete Base. |
| Animation modify | `b.anim`, GUID `b` repeated 32, changes target `d` to `a`. Stage 03 recalculates identity, facts and coverage. |
| Material add / move | Add GUID `c` at `c.mat`: count 2 to 3. Move source plus `.meta` to `moved/c.mat`: same GUID/hash, new logical/source path, count 3; old path leaves active results. |
| Move outside / return | Move GUID `c` outside `Assets/Refresh`: count 3 to 2. Return as `returned.mat`: count 2 to 3, same GUID/hash with current path. |
| GUID replacement | `returned.mat` GUID `c` to `e`; bytes/hash unchanged, old identity removed, count 3. |
| Delete and unresolved targets | Delete `a.mat`: count 3 to 2. Surviving Animation and Material references to GUID `a` remain unresolved facts; they are accountable source data, not orphaned resource identities. |
| Unchanged / empty | Stage 10 has no duplicate rows. Delete Animation: count 1. Delete final Material: count 0; expected/results/facts/diagnostics/deferred all empty, including a repeated empty publication. |
| Source/manifest race | Append source bytes after manifest seal and before ordinary worker launch: `manifest_source_drift`; no publication, old active unchanged. This is not simultaneous parse-time mutation evidence. |
| Generation/read boundary | Hold an opened reader through actual stage-02 publication: full old payload/generation retained. Old search cursor accurately rejects with `generation_changed`; newly opened reader uses the new complete generation. |
| Failed candidates | Bad YAML, cancellation, input limit, duplicate GUID and four pre-pointer publisher fault points retain old active and immutable generation bytes. Duplicate GUID rejects before worker launch. No claim about every post-pointer failure window. |
| Observation/application | Generated journal baseline, post-fence pending event, confirmation recovery/idempotence, wrong-generation rejection and failed/cancelled no-ack checks pass. Post-fence test appends an observation after fence; actual source update occurs before fence. |

All paths above are under the generated `Assets/Refresh` scope. Exact complete
fixture-text source hashes, GUIDs, facts/coordinates, diagnostics/deferred and
per-stage expected counts are frozen in
`.codex-artifacts/task300-resource-change-maintenance/matrix.json`. Runtime
epochs and generations bind each expected set to the actual exported request;
coverage hashes are independently recomputed from that set. No expected value
was substituted from Provider/query output to accommodate a failure.

Verification:

- `t300-a2`: refresh 10 groups, 17 ordinary worker processes, 13 successful
  generations; 252.727 seconds including cold isolated-cache restore.
- `t300-c1`: maintenance 5 ordinary workers / 3 successful generations,
  31 observation checks, 6 capture regressions and 25 query controls; 69.482
  seconds. Both runs separately built Harness and Production with zero
  warnings/errors. They share the same 487-input source seal and 10 lock hashes:
  `09b8773eb01075d6431df937dcfb16cb7c7b6e2cfae33857f4b1ef07330fc7f0`.
- Local oracle check: all 451 exported file hashes/lengths match; 13 published
  databases have exactly the independently expected GUID set in all five
  resource tables, including empty generations, plus exact complete reader
  payload and recomputed coverage. This is development self-check, not the
  independent Verifier verdict.
- All 22 launched worker PID/start identities are absent at final closure;
  both successful work roots were removed by the runner. Heartbeat/pipe/read
  handle ownership follows the existing joined/disposed harness paths.
  Persistent environment checks report unchanged. No full regression or
  additional concurrency/storage selector was run.

First failure remains immutable at
`.codex-artifacts/unityresdb-validation/evidence/project-service/task300-formal-refresh-20261110a`:
59.087 seconds, both graphs built clean, ordinary worker launch failed with
`Win32Exception 267` at an overlong generated working directory. No resource
control completed. The new run shortens only ValidationRoot/RunId (worker
working directory 196 characters), keeping source and assertions unchanged.
The failed runner also removed its owned work root. A local closure-report
PowerShell expression typo is preserved separately; only
`worker-closure-final.json` is complete closure evidence, retaining the original
22 process snapshots and corrected work-root metadata.

Evidence and retirement: TASK-300/parent owns the immutable failed/successful
exports, matrix, stable Coder snapshot/report and review references until the
ResdbTest maintenance decision/review is closed and explicit evidence retirement
is agreed. `.codex-artifacts/t300` has its validation root-owner marker; its
cache is reclaimable task tooling after no referencing run/review remains and
the normal owned-root cleanup boundary is met. Successful/failed run work roots
are already reclaimed; no helper process or anonymous generated project is
retained without an owner. Published test databases retained in exports are
review evidence, not live consumers or unmanaged active generations.

This PASS proves the local generated-input matrix only. Actual Unity callbacks,
per-mutation automatic ResdbTest maintenance, source changes concurrent with an
active Full worker, and live query/generation timing remain future acceptance
items. ZT, scale/performance, Prefab/Scene, Enrichment and release remain outside
this result. This card does not authorize a live attempt.

## Next

- Actor: Planner
- Action: decide whether to prepare a separately authorized ResdbTest live
  maintenance attempt; retain this local PASS and its explicit future gaps.

Completed: Local resource-change matrix and proportional generated checks PASS;
independent read-only review PASS.
Next actor: Planner
Next action: Decide whether to prepare a separately authorized ResdbTest live maintenance attempt.
