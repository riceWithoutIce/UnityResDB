# TASK-036: Prepare source-bound projection evidence

## Status

BLOCKED

- Parent task: `TASK-035`
- Depends on: `TASK-020`, `TASK-033`, `TASK-034`
- Roadmap capability: `Rebuild Projection Gate`, source-bound route evidence
- Active actor: `User/Planner` (B2 budget/design decision)
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task joins the immutable Dataset contract, current
  production settings, Stable Reader identity checks, YAML prefix admission,
  pair publication, and privacy boundaries. A shallow extension or a guessed
  route could make TASK-035 report an ineligible Dataset as eligible.

## Decision and baseline

`TASK-035` is blocked because the accepted Dataset capture does not contain
`projection-route-evidence.json` or `projection-settings.json`. The Dataset
record contract contains logical classification and source/meta content locks,
but it does not contain the source-bound YAML prefix admission or the effective
route mode needed to reproduce production routing.

Dataset-only inference from extension, Provider, length, or the absence of an
artifact is rejected. This task therefore prepares a narrow source-bound
materializer. It must use the existing production route owners and stable
source/meta identity checks, while keeping raw private content out of the
published artifacts and task history.

Until this task has a reviewed result, `TASK-035` remains `BLOCKED`. Its current
no-source-reopen rule is not silently changed by this card. A later User/Planner
decision must explicitly accept the source-bound preparation addendum before
any private source read is authorized.

## Objective

Add and validate one bounded evidence-preparation path that can, after explicit
User authorization, derive the two canonical capture-level artifacts required
by the Rebuild Projection Gate from the existing immutable Dataset and the
exact source state it represents:

- `projection-settings.json`: the current effective
  `IndexWorkerAttemptSettingsHandoff`;
- `projection-route-evidence.json`: one canonical, ordered production route
  decision for every indexed Dataset record, bound to the Dataset records
  digest, settings/profile digests, effective mode, and source-bound YAML
  prefix admission where applicable.

The path must be usable by a later fresh TASK-035 admission, but it must not
execute projection, Full Rebuild, or any external index.

## Scope

- Add the narrowest production-shaped materializer/coordinator needed to read
  the Dataset JSONL stream, load the effective settings/profile, revalidate
  source and `.meta` locks, and call the existing identity-only, ordinary YAML,
  and document-range/v4 route owners.
- Reuse the existing canonical artifact codecs and route-evidence schema where
  possible. Do not create a second route classifier or calibration algorithm.
- Add generated, positively owned fixtures and a focused selector named
  `focused-projection-route-evidence`. The fixtures must exercise opaque/code,
  ordinary YAML, admitted large-YAML/v4, and the relevant fail-closed paths.
- Add only the contract/documentation clarification needed to describe this
  source-bound preparation step and its authorization gate. Do not rewrite
  immutable TASK-035 or earlier attempt results.
- Keep all generated data under one disposable validation root with explicit
  ownership and create-new publication semantics.

## Stages and authorization gates

### Stage A: implementation and synthetic contract checks

Stage A is the only stage covered by task creation. It uses generated files
only; it does not open the private Dataset, project `Assets`, Packages, source,
or `.meta` files.

The focused fixtures must prove at least:

- valid identity-only and ordinary-YAML decisions use the existing production
  readers/route owners;
- a large-YAML candidate is admitted only when the effective mode is
  `automatic`, strong source and meta identities match, and the prefix probe
  (maximum 4096 bytes) is admitted;
- `off`, `manual_only`, missing prefix admission, missing/stale settings,
  source/meta length or digest drift, weak identity, reparse/containment escape,
  cancellation, timeout, and malformed/duplicate records fail closed;
- final source identity is rechecked after the route decision and before
  publication;
- the two artifacts are canonical UTF-8 LF JSON, are bound to the same Dataset
  record digest and settings/profile values, cover the complete indexed set in
  canonical order, and never contain raw source bytes, YAML prefixes, private
  paths, GUIDs, machine identity, or raw errors;
- a crash, partial write, ownership conflict, or cleanup failure cannot leave a
  pair that a reader would accept. Unrelated existing evidence is never
  adopted or overwritten.

Stage A stops at its focused result. It does not generate a private evidence
  pair and does not authorize TASK-035.

### Stage B1: JSONL-only candidate-volume estimate (separate User gate)

After a reviewed Stage A result, the User may authorize one read-only estimate.
It may inspect the small capture receipt/Manifest and stream
`records-by-path.jsonl` once to report only sanitized counts, byte totals, and a
proposed source-read budget. It must not enumerate or open project resources,
read source or `.meta` content, infer a route, or publish either evidence
artifact. Dataset/private identities and record paths stay out of the report.

Target duration is `<= 5 minutes`; the hard workflow stop is `10 minutes`.
Malformed, drifting, oversized, or unexpectedly slow input stops the estimate
without retry. A proposal above the later `600s` source-bound budget is
`BLOCKED` and must not advance to B2.

### Stage B2: source-bound evidence materialization (second User gate)

Only after B1 produces a bounded proposal and the User authorizes that exact
proposal may one materialization run start. The run must:

1. Validate the accepted capture receipt, Manifest, records digest, scope, and
   output ownership without replacing the immutable Dataset.
2. Load and pin the current effective settings/profile. A settings or profile
   drift during the run is a fail-closed outcome.
3. Stream the locked JSONL records once. For each indexed record, resolve only
   within the declared logical roots/excludes and revalidate the Dataset source
   and `.meta` byte length, SHA-256, and strong Windows identity through the
   existing Stable Reader. No raw source or meta content may be persisted.
4. For YAML candidates, take at most the existing 4096-byte prefix from the
   same stable source session used for the identity proof and invoke the
   production admission/route owner. For opaque/code and ordinary YAML, use
   their existing production lane decisions; do not substitute an extension or
   size guess. `off` and `manual_only` must remain ordinary/non-v4 production
   outcomes, or return `BLOCKED` when the downstream contract cannot accept
   them.
5. Recheck settings, source/meta identity, canonical record order, and all
   bindings before publishing. Publish the settings/evidence pair through a
   create-new owned staging directory and an atomic pair-level commit marker or
   directory transition. A partial pair is never readable as valid evidence.
6. Remove only current-invocation-owned staging and verify cleanup. On any
   cancellation, timeout, drift, I/O, ownership, publication, or cleanup
   failure, return a source-free `BLOCKED`/`INCONCLUSIVE` result and publish no
   eligible pair.

The hard run bound is `600 seconds` from command start. No retry, alternate
Dataset, fallback route, scope change, force-kill, or projection execution is
allowed. Even a successful pair only hands back to Planner for a fresh TASK-035
admission; it does not authorize Stage B projection or Full Rebuild.

## Constraints

- Coder is the sole repository writer. Verifier is read-only and reviews a
  stable Coder Result or an explicitly authorized operational evidence run.
- Do not change the Representative Dataset schema, recapture the Dataset, or
  rewrite/copy/move/normalize its Manifest or JSONL. If the existing locks are
  insufficient for a source-bound proof, return `BLOCKED` with the exact gap
  instead of weakening the proof or inventing a new Dataset format.
- Do not infer `large_yaml_v4` from extension, Provider, length, or a synthetic
  calibration. Use the production settings, strong identities, and the
  source-bound prefix admission result.
- Do not persist or print private project paths, Dataset/capture/run IDs,
  logical resource paths, GUIDs, raw source/meta bytes, YAML prefixes, machine
  identity, endpoints, PIDs, usernames, or raw logs. Contract-required opaque
  digests may remain inside canonical artifacts but are sanitized in results.
- Do not launch, create, close, reconnect, or reconfigure Unity or Unity MCP.
  If an unexpected Unity prerequisite appears, stop and notify the User.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not run projection, Index, Full Rebuild, Forensic Capture, external
  project scans, performance matrices, full regression, or unrelated suites.
- Do not stage, commit, push, clean protected FixtureProject/Library state, or
  overwrite historical evidence. Task creation and handoff do not require a
  Git commit.
- The single-writer and bounded-read rules apply across subagent and independent
  session modes. No duplicate writer or automatic fallback is allowed.

## Non-goals

- No private Dataset projection, TASK-035 Stage B, real Full Rebuild, or
  external index.
- No second Dataset capture, source inventory, broad Assets/Packages scan, or
  user-facing Unity command.
- No route/parser/provider/calibration redesign, SQLite work, UI work, or
  performance optimization beyond reporting the bounded source-read estimate.
- No automatic modification of TASK-035's frozen acceptance contract or
  automatic transition of any task state.

## Acceptance Criteria

- [ ] Stage A has one source-bound materializer design and generated fixtures
      that call the existing production route owners rather than test-only
      route decisions.
- [ ] Stage A proves canonical settings/evidence binding, complete indexed
      coverage, pair-level create-new publication, ownership, cleanup, and
      fail-closed behavior for drift/cancellation/partial publication.
- [ ] The focused selector is bounded and passes with the declared restore/build
      and one adjacent `focused-rebuild-projection-input` check when shared
      code is changed.
- [ ] B1 is performed only after explicit User authorization and returns a
      sanitized candidate-volume/time proposal without source/meta reads.
- [ ] B2 is performed only after a second explicit User authorization, uses one
      `600s`-bounded source-bound run, and emits the two canonical artifacts or
      a source-free blocked disposition without modifying the Dataset.
- [ ] Planner receives a clear handoff to a fresh TASK-035 admission; no
      projection or Full Rebuild is started by this task.

## Verification

- Stage A commands: one pinned locked restore, one serial Release/win-x64
  `--no-restore` build, then at most one
  `Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
- Adjacent regression: `focused-rebuild-projection-input` once only when the
  shared adapter/codec path changes; otherwise `NOT RUN`.
- Expected Stage A duration: `<= 10 minutes`; stop on the first build, selector,
  ownership, evidence, cleanup, source-drift, or timeout failure. Do not retry
  or start an Attempt 2 automatically.
- Stage B1 and B2 are operational reads, not default Coder verification. Each
  requires its own exact User authorization and records its own bounded result.
- Verifier performs a focused, read-only review of the stable snapshot and the
  declared evidence. It does not broaden the review to Unity, full regression,
  private resource content, or projection execution.

## Result

Coder appends one immutable Stage A Result with the exact changed files,
source snapshot, bounded commands, exit codes, fixture counts, original error,
cleanup/evidence outcome, and `next_handoff`. The Verifier appends one focused
Verdict without modifying source or evidence. Planner appends only sanitized
Stage B operational results after the corresponding User authorization; prior
attempts and private identities remain immutable and out of the card.

## Next

- Actor: `User/Planner`
- Action: proceed through `TASK-037-route-evidence-read-reduction`; do not
  authorize the current all-record source-bound run.
- Gate: `TASK-035=BLOCKED`; `B1=PARTIAL/BLOCKED`;
  `B2=BLOCKED/NOT AUTHORIZED`.
- Dispatch status: `superseded_by_task_037_design`
- Completion condition: reviewed Stage A PASS plus, if authorized, one
  source-bound evidence result that can be handed to a fresh TASK-035
  admission.

### Coder Result - Stage A Attempt 1 - 2026-09-17

- Result: `PARTIAL / BLOCKED`. The one authorized Stage A validation chain
  stopped at its first build failure. No edit, retry, alternate selector, or
  broader validation followed the failure.
- Source binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `22442fdb49c6d09b6a8aeba2b3930e2b002e5669f26dfb55785946efc3d807d4`,
  repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  and empty Git staging before validation. `git diff --check` passed.
- Stage A implementation surface:
  `ProjectionRouteEvidenceMaterializer.cs`,
  `ProjectionRouteEvidenceMaterializerContractTests.cs`,
  `RepresentativeProjectEntryComposer.cs`,
  `RebuildProjectionInputContractTests.cs`,
  `RebuildProjectionExecution.cs`,
  `RebuildProjectionExecutionContractTests.cs`, `Program.cs`,
  `Run-Contract-Tests.ps1`, and
  `docs/contracts/rebuild-projection-gate-v1.md`.
- Exact command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
  Command exit code: `1`; elapsed time: `45127 ms`.
- Locked restore: `PASS`. Serial Release/win-x64 `--no-restore` build:
  `FAIL`, `0` warnings and `1` error. Original compiler error: `CS1061` at
  `ProjectionRouteEvidenceMaterializer.cs:669`: the
  `DocumentRangeV4ProfileCandidate` value has no
  `ParallelActivationThresholdBytes` member. Wrapper original error:
  `dotnet failed with exit code 1.`
- TASK-036 focused fixtures: `NOT RUN` (`0/6`); adjacent TASK-033 focused
  fixtures: `NOT RUN` (`0/6`). No fixture verdict is inferred from the build
  failure. Original selector error: `无` because the selector did not start.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260917T060759465Z/result.json`;
  evidence status `failure`, original error preserved, cleanup `removed`,
  cleanup error `none`, and the exact owned run root is absent.
- `NOT RUN`: any retry or second restore/build/selector; private Dataset,
  Manifest, or JSONL reads; project Assets, Packages, source, or `.meta`
  reads; projection; Index; Full Rebuild; Stage B1; Stage B2; Unity/MCP;
  Runtime/deploy; other suites; full regression; performance or race-stress
  matrices; AIServer Memory/Wiki; staging; commit; push; protected-state
  cleanup or change.
- Next actor: `User/Planner`. Next action: decide whether to authorize a new
  repair attempt for the recorded compile blocker. `next_handoff` is
  `blocked_before_verifier`; B1 and B2 remain `NOT AUTHORIZED`.

### Repair Authorization - Stage A Attempt 2 - 2026-09-17

- User authorized one new, narrow repair attempt for the Attempt 1 compile
  blocker only. The permitted implementation change is the member-name
  correction in `ProjectionRouteEvidenceMaterializer.cs`; no route, schema,
  Dataset, privacy, or authorization semantics may change.
- Verification remains bounded to one pinned locked restore, one serial Release
  `win-x64 --no-restore` build, and, only after a successful build, one focused
  `focused-projection-route-evidence` selector (with the declared adjacent
  check only if shared code is touched). No retry or automatic Attempt 3.
- `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`; private Dataset and project
  resource reads remain prohibited.
- Next actor: `resdb.coder.deep`; next action: execute this repair attempt and
  append an immutable Result with `next_handoff`.

### Coder Result - Stage A Attempt 2 - 2026-09-17

- Result: `COMPLETE / PASS`. Attempt 2 applied only the authorized compile
  correction in `ProjectionRouteEvidenceMaterializer.cs`: the v4 threshold
  check now reads the validated Scene provider profile's
  `ParallelActivationThresholdBytes` member. No route, schema, Dataset,
  privacy, or authorization behavior was changed.
- Source binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`,
  source snapshot
  `ab2c1debac62e870306842790979cd39058d03cc1adfcc2db3cfc734ecd29e04`,
  and no staged files. The nine validation lock digests matched before and
  after the run; the established nine-lock manifest digest remains
  `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`.
- Exact command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-projection-route-evidence -HardTimeoutSeconds 600`.
  Command exit code: `0`; canonical wrapper elapsed time: `35255 ms`.
- Locked restore: `PASS`. Serial Release/win-x64 `--no-restore` build:
  `PASS`, `0` warnings and `0` errors. Focused TASK-036 selector: `6/6`.
  The selector's declared adjacent TASK-033 projection-input checks also
  passed `6/6`.
- Original error: `无`. Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260917T065515426Z/result.json`;
  status `success`, command identity
  `project-service-focused-projection-route-evidence`, retained log tail
  records TASK-036 `6/6` and adjacent TASK-033 `6/6`, cleanup `removed`,
  cleanup error `none`, and the exact owned run root is absent.
- `NOT RUN`: any second restore/build/selector or retry; private Dataset,
  Manifest, JSONL, project Assets/Packages/source/`.meta`; B1; B2; projection;
  Index; Full Rebuild; Unity/MCP; Runtime/deploy; other suites; full
  regression; performance or race-stress matrices; AIServer Memory/Wiki;
  staging; commit; push; protected-state cleanup or change.
- Next actor: `resdb.verifier.deep`; next action: perform the authorized
  focused, read-only review against this stable Attempt 2 snapshot and
  canonical evidence. `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`;
  `next_handoff=resdb.verifier.deep`.

### Verifier Result - Stage A Attempt 2 - 2026-09-17

- Verdict: `PASS`. No `P1`, `P2`, or `P3` finding was identified in the
  frozen Attempt 2 review.
- Binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, empty staging, source snapshot
  `ab2c1debac62e870306842790979cd39058d03cc1adfcc2db3cfc734ecd29e04`,
  repository identity, and the nine-lock aggregate digest all match the Coder
  Result.
- Repair scope: the invalid profile member access was replaced with the
  validated unique Scene provider's
  `ProviderProfiles[0].ParallelActivationThresholdBytes`. Existing settings
  validation requires one enabled Scene provider and binds its threshold to
  the handoff. The review found no route, settings, or source-bound semantic
  weakening.
- Evidence: canonical result
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260917T065515426Z/result.json`
  is self-consistent: `status=success`, elapsed `35255 ms`, TASK-036 `6/6`,
  adjacent TASK-033 `6/6`, original error `none`, cleanup `removed`, and the
  owned run root is absent. The wrapper sequence and source/lock drift checks
  are consistent with exit `0`.
- Contract review: automatic mode, maximum 4096-byte prefix, production route
  owners, strong source/meta identity, terminal identity/settings recheck,
  canonical pair binding, create-new commit marker, ownership, cleanup, and
  fail-closed paths remain present.
- Historical original error: Attempt 1 retains `CS1061` at
  `ProjectionRouteEvidenceMaterializer.cs:669` and wrapper error
  `dotnet failed with exit code 1.` Attempt 2 original error is `none`.
- Residual risk: successful cleanup did not retain full restore/build stdout,
  so the exact `0 warnings / 0 errors` detail is accepted from the stable Coder
  Result; the canonical wrapper success independently binds completion of the
  chain. This verdict covers generated synthetic Stage A only.
- `NOT RUN`: Verifier did not rerun restore/build/selectors; read private
  Dataset/Manifest/JSONL or real Assets/source/`.meta`; execute B1, B2,
  projection, Index, Full Rebuild, Unity/MCP, Runtime/deploy, other suites,
  full regression, performance/race matrices, AIServer queries, staging,
  commit, push, or protected-state cleanup.
- Completed: TASK-036 Stage A implementation and focused review.
- Next actor: `User/Planner`.
- Next action: decide whether to authorize Stage B1, the single JSONL-only
  candidate-volume estimate. `B1=NOT AUTHORIZED`; `B2=NOT AUTHORIZED`;
  TASK-035 remains `BLOCKED` and is not automatically retried.
- `next_handoff`: owner `User/Planner`; action decide Stage B1 authorization;
  gate `Stage A PASS / B1 NOT AUTHORIZED / B2 NOT AUTHORIZED`;
  dispatch_status `awaiting_user_decision`.

### Stage B1 Authorization - 2026-09-17

- User authorized exactly one read-only JSONL candidate-volume estimate under
  the Stage B1 contract. The accepted small capture receipt and Manifest may be
  read, and `records-by-path.jsonl` may be streamed once with a structured JSON
  parser.
- The result may contain only sanitized aggregate counts, locked byte totals,
  elapsed time, an upper bound for prefix probes, and a proposed B2 source-read
  time/budget. Private paths, logical record paths, GUIDs, Dataset/capture IDs,
  per-record digests, raw records, and raw content must not be emitted or
  persisted.
- No project resource enumeration or source/`.meta` read is authorized. No
  settings/route inference, evidence publication, B2, projection, Index, Full
  Rebuild, Unity/MCP, build/test, repository write, retry, commit, or push is
  authorized.
- Target duration is `<=5 minutes`; hard stop is `10 minutes`. A malformed,
  drifting, oversized, unexpectedly slow, or estimated-over-`600s` input must
  stop fail-closed and return to User/Planner.
- Next actor: `resdb.verifier.deep`; next action: perform Stage B1 once and
  return a sanitized result to Planner. `B2=NOT AUTHORIZED`.

### Stage B1 Result - 2026-09-17

- Disposition: `PARTIAL / BLOCKED`. The single JSONL-only estimate completed,
  but the current B2 proposal exceeds its hard time budget. B2 remains
  `BLOCKED / NOT AUTHORIZED` and no source-bound materialization may start.
- Dataset binding: bounded discovery stayed inside the authorized project's
  existing `Library/ResDB` ownership/capture tree. Of three historical records
  files, exactly one matched TASK-020's frozen `61,201,068` records bytes. Its
  small Manifest and terminal result/status bindings matched the accepted v1
  published `performance_target_missed` capture with `135,588` records, strong
  identity, complete revalidation, equal pre/post inventory binding, and no
  cancellation. No private path, ID, or digest is persisted here.
- Exactly-once proof: `System.Text.Json` opened the JSONL read-only once and
  performed one sequential pass with zero seeks and no retry. It parsed
  `135,588` records through EOF at byte `61,201,068`; no full JSONL hash,
  sample, raw record/path/GUID/digest output, or persisted helper output was
  produced. The helper wall time, including receipt validation, was
  `61,499 ms`.
- Sanitized Manifest aggregates: `133,432` indexed, `2,149` missing-meta,
  `0` orphan-meta, and `7` invalid-meta records. Provider totals are `54,520`
  identity-only and `78,912` Unity YAML records. Resource classes are `3,748`
  code-target, `50,772` opaque, and `78,912` YAML candidates.
- Locked indexed bytes: source `76,803,031,545`, meta `167,653,534`, combined
  `76,970,685,079`. YAML candidates account for `78,912` records,
  `31,708,529,958` source bytes, and `14,468,312` meta bytes.
- Prefix-probe upper bound: at most `78,912` probes and `323,223,552` bytes
  (`count * 4096`). This is a conservative volume bound only; it is not an
  actual v4 route count and no settings or route was loaded or inferred.
- B2 budget: the conservative read upper bound is `77,355,109,699` bytes.
  TASK-020 telemetry records `77,477,311,846` bytes over `3,295.327s`, or
  approximately `23,511,267 B/s`. Byte scaling plus a `1.25` contingency gives
  a conservative B2 estimate of `4,187s`, roughly seven times the `600s` hard
  bound. This independently requires `B2 proposal=BLOCKED`.
- Original errors: a pre-stream small-receipt viewer hit the local API error
  `Multiple ambiguous overloads found for Parse`; it occurred before the JSONL
  opened and was corrected with a structured small-JSON parser. At closeout,
  the helper reported the false positive `B1_JSONL_STATE_SET_DRIFT` because it
  required a physical map key for the already matched zero-count
  `orphan_meta` state. Per the no-retry contract, no second JSONL read occurred.
- Evidence limitation: each expected state count was compared during the
  completed stream. Independent post-close provider/resource/byte accumulator
  comparisons are `NOT AVAILABLE / NOT RUN` because the helper stopped at the
  zero-key false positive. The aggregate values above are the frozen Manifest
  values and must not be represented as a second independent JSONL proof.
- `NOT RUN`: B2; source/meta enumeration or reads; Assets/Packages;
  settings/profile/route inference; evidence publication; projection; Index;
  Full Rebuild; Unity/MCP; restore/build/tests; AIServer; repository/task-card
  writes by the read-only executor; retry or second JSONL read; Git operations.
- Completed: one authorized Stage B1 JSONL-only pass, stopped fail-closed.
- Next actor: `User/Planner`.
- Next action: retain B2 as blocked and decide whether a future task may change
  the evidence design or its explicit time budget. Do not authorize B2 under
  the current `600s` contract and do not retry TASK-035.
- `next_handoff`: owner `User/Planner`; action B2 design/budget decision; gate
  `B1 PARTIAL/BLOCKED / B2 BLOCKED AND NOT AUTHORIZED`;
  dispatch_status `returned_to_user_planner`.
