# TASK-054: Projection route/settings evidence prerequisite

## Status

BLOCKED

- Parent task: `TASK-033`
- Depends on: `TASK-020`, `TASK-021`, `TASK-022`, `TASK-023`, `TASK-024`,
  `TASK-025`, `TASK-033 Stage A`
- Roadmap capability: `Rebuild Projection Gate`, source-bound evidence
  prerequisite for sanitized Dataset projection
- Active actor: `User/Planner` (source-bound plan exceeds the 600s hard bound)
- Active writer: `none`

## Objective

Produce and verify the two capture-level artifacts required by TASK-033 Stage
B for the already published Stage 4A Dataset: the effective projection settings
evidence and the production route-admission evidence. Bind both artifacts to
the immutable Dataset records stream and the reviewed execution profile without
reopening project sources.

## Scope

- Reuse the existing published Dataset Manifest, capture receipt/status, and
  records JSONL as the only Dataset inputs.
- Produce one canonical `projection-settings.json` and one canonical
  `projection-route-evidence.json` at the same capture level as the Dataset.
- Bind settings to the reviewed mode, effective profile, threshold and
  configuration identity used by the production route.
- Bind every indexed Dataset record to exactly one production route owner:
  `identity_only`, `ordinary_yaml`, or `large_yaml_v4`; preserve explicit
  `not_applicable`/`not_admitted` YAML prefix outcomes where required.
- Verify canonical JSON, stable LF encoding, record count/order, Dataset
  records digest, settings/profile binding, route ownership, and positive
  output ownership/cleanup.
- Return a source-free evidence receipt that TASK-033 can consume once, then
  leave the Dataset unchanged.

## Acceptance Criteria

- [ ] Existing published Manifest, receipt/status and records JSONL are opened
      only once in a bounded sequential pass; no second Dataset capture is
      created.
- [ ] No `Assets`, Packages, source files, `.meta` files, Unity, Unity MCP,
      Runtime, Index or Full Rebuild operation is started.
- [ ] `projection-settings.json` and `projection-route-evidence.json` are
      created only below the positively owned capture/report root, with no
      private paths, resource GUIDs, logical resource paths, raw records or
      content digests copied into tracked files, task text, or console output.
- [ ] Both artifacts are canonical, bounded, UTF-8 LF JSON and mutually bind
      the Dataset record stream, effective settings/profile, route policy and
      source snapshot identity.
- [ ] Route evidence reconciles every indexed record exactly once and fails
      closed on missing, stale, duplicate, reordered, unsupported, or
      inconsistent evidence.
- [ ] Missing input, drift, cancellation, I/O, ownership or cleanup failure
      returns `BLOCKED`/`INCONCLUSIVE` and never fabricates evidence.
- [ ] Existing TASK-033 Stage A fixtures remain unchanged; no projection
      algorithm, schema semantics, or production Worker route is redesigned.

## Constraints

- Coder is the sole writer; Verifier is read-only and reviews one stable
  Coder result only.
- At most one bounded restore/build/selector chain may be used if source code
  changes are required; stop at the first behavioral failure and do not retry
  automatically.
- Do not query AIServer Memory/Wiki.
- Do not stage, commit, push, clean protected state, or modify existing Dataset
  files, reports, runtime directories or bridge state.
- Do not infer route ownership from extension/provider alone when production
  admission evidence is absent; absent evidence must remain fail-closed.

## Verification

- Focus only on the artifact producer, canonical bindings, route reconciliation,
  ownership and cleanup.
- The Verifier must not rerun Unity, MCP, Runtime, Index, Full Rebuild or
  representative-resource work.
- On PASS, hand the immutable evidence to TASK-033 Stage B; on FAIL/BLOCKED,
  return one consolidated finding without dispatching an unrelated repair.

## Next

- Actor: `Coder` (`resdb.coder.deep`)
- Action: implement or invoke the supported source-free evidence producer for
  the existing Dataset capture, then run the bounded focused verification.
- Gate: do not resume TASK-033 Stage B or authorize representative Full Rebuild
  until both artifacts are independently verified and bound.
- Dispatch status: `ready_for_coder_authorization`

## Coder Result - bounded inspection (2026-09-24)

- Functional verdict: `BLOCKED`; evidence status: `NOT_STARTED`.
- The Coder inspected the repository-local evidence layout and found no
  capture-level `projection-settings.json`, `projection-route-evidence.json`,
  or committed projection-evidence binding that could be safely associated
  with the immutable Dataset. A pre-bound Dataset root and supported producer
  binding were not available in the task-visible checkout/task contract.
- No artifacts were fabricated and no producer was invoked. Changed files:
  `none`; cleanup: `not_applicable`; route/settings binding: `unavailable`.
- `NOT RUN`: Dataset records stream, source/`.meta`, Assets, Packages, Unity,
  Unity MCP, Runtime, Index, Full Rebuild, Forensic Capture, restore/build,
  focused selector, Git stage/commit/push, and AIServer Memory/Wiki.
- Remaining risk: TASK-033 Stage B cannot safely resume until Planner supplies
  an exact logical Dataset identity plus a supported source-free producer
  binding. Guessing from counts, extensions or unbound files would violate
  fail-closed evidence requirements.
- `next_handoff`: owner=`User/Planner`; action=`provide or authorize the
  supported Dataset/evidence binding, or defer this prerequisite`; gate=`do
  not create route/settings artifacts or rerun TASK-033 Stage B`;
  dispatch_status=`awaiting_dataset_binding`.

Completed: TASK-054 bounded inspection stopped before any Dataset read or
write because the required immutable binding was unavailable.
Next actor: User/Planner
Next action: decide the Dataset binding prerequisite.

## Planner Authorization Addendum - source-bound backfill (2026-09-24)

- User selected option 1: one bounded backfill for the existing published
  Stage 4A Dataset. This addendum supersedes the earlier source-free-only
  constraint for this backfill, without changing TASK-033 Stage B itself.
- Logical binding: Dataset ID `67fef12c-6d8e-4710-ac61-1290c433a6cc`,
  Manifest SHA-256 `81f91ee147a062ead8c1b67d17b877676784e1a9179565b47f237799cfdd32cc`,
  records SHA-256 `8188baa3476b0333c7ad4bcc76151b8c35bf5bda56385c62d2e12f09cd2c90b6`,
  records length `61,201,068` bytes, scope SHA-256
  `9191a231e771b93bd6a8d39eec8f6bc63ea25c58182833420737b3e8259d6a17`.
  The physical project/Dataset path stays in local execution parameters, not
  this card.
- Use the existing `projection-route-evidence-plan` source-free read to bound
  candidate count and bytes. If its conservative estimate exceeds the
  materializer's `600s` hard bound, stop before source reads.
- If admitted, invoke `projection-route-evidence-materialize` once. It may
  reopen only Dataset-listed prefix-dependent YAML source and matching `.meta`
  for stable lock and v4 prefix admission. Identity-only and deterministic
  ordinary YAML must not reopen source content. No source mutation is allowed.
- The producer publishes a canonical three-file committed pair:
  `projection-settings.json`, `projection-route-evidence.json`, and
  `projection-evidence.commit.json`. TASK-033 Stage B remains source-free and
  may resume only after this pair is verified. A planning pass plus one
  materialization Dataset pass is permitted; this replaces the earlier
  single-pass wording for this authorized attempt.
- No Unity, Unity MCP, Runtime deployment, Index, Full Rebuild, Forensic
  Capture, Git stage/commit/push, or unrelated cleanup is authorized.
- `next_handoff`: owner=`Planner/Coder`; action=`run bounded source-free plan,
  then at most one source-bound materialization if admitted`; gate=`600s
  materialization bound and fail-closed identity/ownership checks`;
  dispatch_status=`authorized`.

## Stage 4A Backfill Plan Result - 2026-09-24

- Result: `BLOCKED` at the planned read-volume gate. The exact published
  Stage 4A Dataset was located in the locally configured representative
  project. Its Manifest SHA-256 matched the frozen binding and the records
  file length was `61,201,068` bytes. The physical path remains local and is
  intentionally omitted from this card. This corrects the earlier bounded
  Coder inspection's scope-limited statement that the Dataset was unavailable
  in its checkout; no historical result was overwritten.
- One source-free `projection-route-evidence-plan` invocation succeeded,
  exit `0`. Its canonical result classified `133,432` indexed records:
  `54,520` identity-only, `78,895` deterministic ordinary YAML and `17`
  prefix-dependent YAML. The latter require `15,402,390,868` source bytes
  and `2,635` meta bytes under the frozen source-lock strategy.
- Conservative read volume, including the records JSONL, is
  `15,463,594,571` bytes. The existing TASK-020-scaled model estimates
  `822,138 ms`, above the materializer's `600,000 ms` hard bound;
  `within_materialization_hard_bound=false`.
- The source-bound `projection-route-evidence-materialize` command was not
  started. No source or `.meta` content was opened, and no settings, route
  evidence or commit marker was created. No Unity/MCP, Runtime, Index,
  Full Rebuild, Git, or protected-state cleanup occurred.
- `next_handoff`: owner=`User/Planner`; action=`decide whether to design a
  bounded route-admission evidence method that avoids the 15.40 GB full
  source-lock read, or explicitly authorize a separately bounded longer
  backfill`; gate=`do not materialize under the 600s contract, do not resume
  TASK-033 Stage B, and do not start a representative Full Rebuild`;
  dispatch_status=`awaiting_design_or_budget_decision`.

Completed: exact Dataset binding and one source-free read-volume plan.
Next actor: User/Planner
Next action: choose a redesigned admission method or a separately authorized
longer backfill attempt.

## Planner Design Check - bounded prefix evidence (2026-09-24)

- User authorized option 1: investigate an admission method that avoids the
  `15,402,390,868`-byte complete source-lock read. This is design authorization,
  not authorization to weaken the frozen evidence contract, run materialization,
  or change the `600s` bound.
- The published Dataset record carries source/meta byte lengths and complete
  SHA-256 locks, but no capture-time YAML prefix, prefix admission receipt, or
  durable source identity/change journal. The production locked source session
  computes its SHA-256 only after consuming the entire source stream; its
  terminal result compares that hash with the Dataset lock.
- Consequently, reading only the current 4096-byte prefix can determine a
  current-file admission candidate, but cannot prove that prefix belongs to
  the already published Dataset content. Length, timestamps, file identity,
  and sparse samples cannot substitute for complete content equality. Under
  the current immutable Dataset and route-evidence contract, option 1 cannot
  produce an eligible committed pair without reading the complete candidate
  sources or locating independently authenticated capture-time prefix evidence.
- Forward design: a future Dataset capture may compute and commit sanitized
  prefix-admission evidence during the same stable source pass that establishes
  each complete content lock. The producer must bind record order, source/meta
  locks, pinned settings/profile, admission owner and capture receipt, then
  retain the existing fail-closed publication and verification rules. This
  requires a new capture and separate authorization; it cannot retroactively
  authenticate the current Dataset's missing prefixes.
- For the existing Dataset, retain `BLOCKED`. The alternatives requiring User
  choice are a separately bounded complete-lock backfill (potentially with a
  measured performance improvement), or a new Dataset capture with integrated
  admission evidence. A prefix-only estimate may be useful diagnostically but
  must not become `eligible_for_user_authorization` for this Dataset.
- No private source, `.meta`, Unity/MCP, Runtime, Index, Full Rebuild, build,
  materialization, Git staging or commit was run for this design check.

Completed: option 1 feasibility check against the published Dataset and
production locked-source contract.
Next actor: User/Planner
Next action: select a bounded full-lock backfill for the current Dataset or
authorize a new integrated capture design; do not resume TASK-033 Stage B yet.

## Roadmap Sync - integrated recapture decision (2026-09-24)

- The current Dataset backfill remains `BLOCKED`; the existing 600-second
  materialization bound is unchanged.
- The selected path is a new integrated Dataset-capture capability. Its single
  stable source/meta pass must establish complete content locks and emit the
  sanitized route-admission receipt needed by TASK-033 Stage B.
- This is the next coherent development task and should include producer,
  contract fixtures, focused Coder verification, and read-only Verifier review
  in one task card. It must not be split into unrelated micro-tasks.
- After that task reaches PASS, create one fresh Dataset capture for the
  representative project. The old Dataset remains immutable and is not
  overwritten or deleted.
- No implementation, new capture, materialization, Unity/MCP, Index, Full
  Rebuild, Git stage, commit, or push was performed by this synchronization.

Next actor: User/Planner
Next action: create and align the integrated Dataset-capture task before any
Coder dispatch.
