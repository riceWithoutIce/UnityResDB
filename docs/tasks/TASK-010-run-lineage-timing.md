# TASK-010: Analyze Run Lineage and Timing

## Status

DONE

- Parent task: `TASK-009`
- Priority: `P1` because unexplained active-generation drift could violate publication authority, while the observed fixture duration is far above the current development guidance.

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: the task is a read-only forensic review of conflicting persistence, publication-lineage, automatic-reconcile, and overlapping performance evidence. It does not authorize implementation work.

## Evidence Snapshot

- Repository HEAD: `bc730b02763ea50e56cb43417bbc12ae95295e4b`.
- TASK-009 card SHA-256 at task creation: `4cc15cc8c6c99015442673e76a4eedcf008b97e69eaa889b1617e2599346dbdf`.
- Published runtime manifest SHA-256: `d5ee7e1cf5c6f48dc59b5cfc9aa6e361dddc73da2a7361b0f20e1635590824f7`.
- Published runtime entry-point SHA-256: `bc5b1eb86fda2d7885d42250c80f349630ea719acad073ee961ecb0386677a9d`.
- Manual-run discriminator: external `full_index`, Worker result schema `resdb-index-worker-result-v3`, lifecycle receipt schema `resdb-project-service-index-lifecycle-v1`, `11/11` processed records, and reported elapsed time `1,099,862 ms`.
- Do not place transient command, job, launch, generation, process, session, or instance identifiers in this tracked card.

## Objective

Use only the immutable evidence already produced by TASK-009 to determine whether the later active generation is a contract-valid successor published by an independent automatic reconcile, or an unexplained active-pointer drift.

Bind the reported `1,099,862 ms` duration to the correct job and decompose the available v3 performance evidence far enough to identify the dominant measured phase or the exact uninstrumented gap. The result must decide whether the next action is an acceptance-criterion correction, a focused Coder defect task, or a focused telemetry task.

## Scope

- `docs/tasks/TASK-009-fixture-runtime-recheck.md` and its immutable Result history.
- `docs/contracts/production-project-runtime-v1.md`.
- `docs/contracts/index-worker-control-v1.md`.
- `docs/contracts/project-service-lifecycle-v1.md`.
- The production Project Service control, Worker control, publication pointer, and immutable generation evidence below `FixtureProject/Library/ResDB/service/external-v1/runtime/`.
- Only the manual TASK-009 job, the generation it published, the current active generation, and one candidate successor job that directly explains the pointer transition.
- Direct protocol or codec definitions may be read only when a field cannot be interpreted from the frozen contracts.
- This task card's sanitized Result section.

## Constraints

- Read-only evidence analysis. Do not modify source, contracts, task history, configuration, generated state, runtime, active pointer, or Unity assets.
- Do not launch, close, restart, or operate Unity, Unity MCP, Project Service, Worker, Sidecar, or any other process.
- Do not submit, repeat, simulate, or repair an index run. Do not invoke Project Control, internal enqueue, legacy Snapshot Build, runtime publication, cleanup, or recovery actions.
- Do not recursively scan `FixtureProject/Library/ResDB`. Inspect file and directory size before reading; permit only one-level enumeration of the exact Worker control and generation directories needed to resolve the two lineages.
- Do not read raw stdout/stderr or broad logs. Use canonical JSON, bounded manifests, SQLite metadata, digests, and task-recorded evidence.
- Do not infer lineage from modification time, directory order, or current-pointer identity alone. Require canonical request/result/receipt/publication hash and generation bindings.
- If active state changes during inspection, record bounded start/end pointer hashes and return `INCONCLUSIVE_EVIDENCE`; do not retry until a preferred result appears.
- Keep wall-clock duration, per-phase wall time, CPU time, byte counters, operation counts, and allocation observations separate. Do not add overlapping metrics or present their sum as elapsed time unless the contract proves they are disjoint.
- The earlier TASK-004 v2 fixture time may be cited only as a non-equivalent historical observation, not as a controlled performance regression baseline.
- Do not run builds, tests, full regression, performance matrices, large-source reads, external-project checks, Git staging, commit, or push.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it for this task.
- The tracked Result must contain no username, drive letter, absolute temporary/cache path, PID, Unity instance ID, command/job/generation/run ID, consumer identity, or raw log.

## Non-goals

- No production fix, acceptance-contract edit, telemetry implementation, or performance optimization.
- No new runtime or Unity evidence.
- No conclusion that four or five Parser lanes caused the fixture duration without source-bound measurements.
- No cleanup or retention decision for existing generated evidence or other task cards.

## Acceptance Criteria

- [ ] Identify the TASK-009 manual job from canonical fields and prove its result, lifecycle receipt, publication marker, immutable generation manifest, and database digest form one internally consistent job closure.
- [ ] Establish whether that job's own `active_generation_after` and terminal receipt agree with its published generation at its publication boundary.
- [ ] Resolve the later active generation to at most one successor job without recording its transient identifier in the tracked Result.
- [ ] If a successor exists, prove whether it is an allowed automatic job, including its reason, independent result/receipt, publication state, immutable manifest/database digest, and ordering after the manual job.
- [ ] Classify the pointer finding as exactly one of `EXPECTED_SUCCESSOR_PUBLICATION`, `UNEXPLAINED_ACTIVE_POINTER_DRIFT`, or `INCONCLUSIVE_EVIDENCE`.
- [ ] Bind `1,099,862 ms` to the manual job or successor job and report every available v3 phase/operation metric with units and ownership.
- [ ] Identify the dominant measured duration or name the precise residual interval that current telemetry cannot attribute; do not infer a cause from totals alone.
- [ ] Record whether the approximately 18-minute observation represents processing, queue/admission waiting, durable I/O, retry/backoff, automatic follow-up work, or an uninstrumented interval, using only direct evidence.
- [ ] Produce one next-action decision: correct the TASK-009 acceptance criterion, create a focused P1 Coder defect task, create a focused telemetry task, or retain a bounded evidence block.
- [ ] Confirm no runtime or repository state was changed and the Result is sanitized.

## Verification

- Evidence identity: recompute the TASK-009 card digest first. If it differs, inspect only the appended immutable section, record the new digest, and do not silently replace the frozen snapshot.
- Pointer stability: read the bounded active pointer once before and once after the exact evidence review; compare hashes without waiting for a preferred state.
- Control evidence: inspect only canonical request/result/status/lifecycle documents for the manual job and at most one direct successor.
- Publication evidence: inspect only the two corresponding immutable generation manifests, markers, database lengths/digests, and read-only SQLite metadata required for lineage.
- Timing evidence: use v3 result/performance fields and related durable status/receipt timestamps; report overlapping metrics separately.
- Expected duration: `<= 10 minutes`. If the bounded review reaches 10 minutes, stop and append `PARTIAL` or `INCONCLUSIVE_EVIDENCE`; do not expand the read set.
- Adjacent regression suite: `none`.

## Result

Verifier appends one concise immutable result containing the evidence digests, lineage classification, normalized timing table, unsupported inferences, original read errors, excluded checks, remaining risk, and one next-action decision.

Raw local identifiers and exact evidence paths remain outside the tracked card. Use stable schema names, hashes, counts, durations, reason codes, and normalized classifications only.

## Next

- Actor: Verifier
- Action: Execute this frozen read-only lineage and timing analysis within the 10-minute budget. Do not run another index or begin a Coder change before the classification is returned to Planner.

### Verifier Result - 2026-09-04 budget-bounded review

- Disposition: `PARTIAL` because the bounded review reached the card's 10-minute wall-clock stop. No further evidence read was started after the budget stop. The evidence already collected is sufficient for the lineage classification below, but this Result does not override the card's mandatory budget disposition.
- Reviewed HEAD: `bc730b02763ea50e56cb43417bbc12ae95295e4b`.
- TASK-009 identity: SHA-256 `4cc15cc8c6c99015442673e76a4eedcf008b97e69eaa889b1617e2599346dbdf`, exactly matching the frozen digest.
- Pointer stability: the bounded active-pointer SHA-256 was `b5b758988317a0dbe152c7440cb05cb136743b37df834d8da4890659f8173896` before and after the exact evidence review. No active-state change was observed.
- Lineage classification: `EXPECTED_SUCCESSOR_PUBLICATION`.

#### lineage closure

- Manual publication: the unique external `full_index` / `manual_full` v3 request has a complete 11-record Manifest receipt. Request, result, status and lifecycle identities agree; the lifecycle is terminal `published`, binds the result hash and published generation, records one successful launch and maximum concurrency one, and is claim-retirement eligible. The result is `published` / `valid_complete`, and its `active_generation_after` equals its own generation.
- Manual evidence digests: request `f6c6fd1a35f33d07d214303d4b02a83ce948d2eb32bce1edac9436aeaa004d63`; result `1a1dee2ea67a96bf93c8a70ff5e5f996c29df502e90ffbc37eb398b186dd0424`; status `6494d6b9d44ba21713fe6b1b2788c73ce5d214f6420421c4f2e11fc9bbad76ac`; lifecycle `b6f589ca34349c1b44c5576a6adddbfd8de5bdd0cdb8cc828c4102338dca918d`; Manifest descriptor `0571de3e746c16b9bd440acd6fa7970b6da555ce1bb9cb941490a0d3ccb8c74d`; generation manifest `1e797f7be39eb6441b7d4adbe0ecff764e5e869a9bfa20a1c2b74824d8b4fc40`; database `6e7219554256e638a0848709efd414886dac9d955d028c5ec1385748ff4fb348`.
- Direct successor: exactly one current-active v3 result has `active_generation_before` equal to the manual generation and `active_generation_after` equal to its own generation. Its terminal completion follows the manual terminal completion by `137,000 ms`. It is an independent internal `Incremental` job with plan reason `watcher_paths`, canonical absence of external command/ack fields, and an independent terminal receipt. This is the contract-allowed automatic reconcile described for a sealed Watcher batch; no second user command is inferred.
- Successor evidence digests: request `7e31cddb5f24e07862072f10fdf0858d83dee4986feccebfaa6b67ec17f8222a`; result `72562cd0c7f1de974ac8d78e63c6c33bbd7e2cda2cb7a33c22fb37d8fe36b3b2`; status `8a24ae3e497ed5f49ee18142678084c65c75876c6f85b897ad0d354f895bfc3d`; lifecycle `feee95d84d98eb679da23dd37214899a7a31d53859a41bb59c29f75aeadab0d3`; Manifest descriptor `0571de3e746c16b9bd440acd6fa7970b6da555ce1bb9cb941490a0d3ccb8c74d`; generation manifest `b30f337528b2f51c7691eed496daa56c7b9a09722b02993b92c3850726658d22`; database `a148785109708fc737a8f083fa2ccf46cdb51c7aef378724f78174c94f61e1bb`.
- Both immutable generation manifests are schema `unity-resdb-external-generation-v1`, `valid_complete`, bind their respective 81,920-byte database digest, and have the matching publication marker (SHA-256 `9f8fb25dd0412c64a5beb6f6fdf2d2aa3b105be343b8acd70b002c2e8e2005fc`). Compatible read-only SQLite inspection returned `integrity_check=ok`, `user_version=4`, and the same expected schema inventory for both databases. The active pointer binds the successor database digest.

#### normalized timing

`1,099,862 ms` is not a job duration. The TASK-009 observation came from `resdb-project-service-status-v1.elapsed_ms`; the direct protocol definition publishes a Project Service adapter Stopwatch that starts with the adapter and is never reset per job. The observation occurred after the successor was active, but its measurement owner is Project Service process lifetime, not the manual or successor Worker. It therefore provides no evidence of processing, queue/admission waiting, durable I/O, retry/backoff, or automatic-work duration. TASK-009's approximately 18-minute run label is unsupported.

| v3 observation | Unit | Manual job | Successor job | Ownership / overlap |
| --- | ---: | ---: | ---: | --- |
| Worker elapsed | ms | 957 | 926 | Whole Worker wall clock |
| Peak Working Set | bytes | 53,706,752 | 55,099,392 | Worker peak observation |
| Stable Reader source read | bytes / us | 98,512 / 123,504 | 98,512 / 98,796 | Source full-read and revalidation |
| Stable Reader meta read | bytes / us | 18,879 / 206,579 | 18,879 / 200,100 | Meta reads, including ordinary final validation |
| Ordinary Provider source read | bytes / us | 16,778 / 266 | 16,778 / 220 | Subset of ordinary execution |
| Ordinary Provider attempts | count | 4 | 4 | Entered ordinary routes |
| Ordinary Provider execution | us | 229,083 | 209,775 | Includes ordinary source read and bridge publication |
| Ordinary bounded remainder | us | 188,524 | 171,417 | Execution minus source-read minus bridge; not pure Parser time |
| Bridge publication | us | 40,293 | 38,138 | Included in ordinary execution; may include queue waits |
| Aggregator writer operations | count / us | 24 / 106,972 | 24 / 86,735 | Writer operations and transaction boundaries; concurrent with producers |
| Aggregator transactions / commits | count | 23 / 23 | 22 / 22 | Physical attempted / successful boundaries |
| Heartbeat updates / durable writes | count | 17 / 10 | 17 / 10 | Update calls / successful status publications |
| Heartbeat durable writes | us | 101,959 | 91,495 | Durable status publication; not additive to Worker elapsed |
| Records manifest / indexed / processed | count | 11 / 11 / 11 | 11 / 11 / 11 | Worker result counts |
| Identities / Facts | count | 11 / 21 | 11 / 21 | Accepted identities / observed Facts |
| Maximum Parser concurrency | count | 2 | 2 | Peak concurrent Parser work |
| Aggregator loops / connections | count | 1 / 1 | 1 / 1 | Writer ownership |
| Queue high-water / backpressure waits | count | 2 / 0 | 2 / 0 | Queue occupancy / wait events |
| Heartbeat sequence / recovered staging | count | 10 / 0 | 10 / 0 | Terminal sequence / recovery observations |
| v4 routing / ordinary / parallel / receipts | count | 4 / 4 / 0 / 0 | 4 / 4 / 0 / 0 | All four routes declined v4; no v4 execution timing exists |

- Dominant single measured field: ordinary Provider execution at `229,083 us` for the manual job and `209,775 us` for the successor. Stable Reader meta time is the next largest named observation. These fields overlap other observations and do not explain an 18-minute interval.
- Exact residual: current v3 telemetry cannot produce an additive phase partition of the `957 ms` or `926 ms` Worker wall clock. Setup, schema/staging construction, scheduling, candidate finalization, validation and atomic publication are not separately timed, while Provider, Stable Reader, Aggregator and heartbeat fields overlap. Their sum must not be presented as elapsed time.

#### limits and handoff

- Unsupported inferences: no evidence attributes `1,099,862 ms` to Parser lanes, Worker processing, queue/admission, durable I/O, retry/backoff, or the automatic successor. TASK-004 v2 timing was not used as a regression baseline.
- Original read errors: the first read-only SQLite client rejected the `STRICT` schema with `malformed database schema (staging_metadata) - near "STRICT": syntax error`; an initial compatible-client invocation then had a local quoting `SyntaxError`. Neither database was modified. A corrected `mode=ro&immutable=1` query using SQLite `3.45.1` returned the successful results above.
- Excluded checks: no Unity, MCP, Project Service, Worker, Sidecar, index, build, test, full regression, raw log, broad directory scan, runtime mutation, source/contract edit, staging, commit or push operation was performed. Existing protected dirty state and an empty staging area were preserved.
- Remaining risk: pointer stability is proven only across this bounded evidence read. The v3 schema does not provide a disjoint full-phase timing partition, but no observed job-duration anomaly remains after correcting the Project Service uptime field ownership.
- Next-action decision: `correct the TASK-009 acceptance criterion`. Accept a later active pointer when one directly chained, fully closed, contract-allowed automatic publication explains it; distinguish Project Service `elapsed_ms` uptime from Worker result `elapsed_milliseconds`. Do not create a Coder defect from this evidence.
- Completed: TASK-009 digest verification, stable pointer comparison, manual closure, direct-successor closure, automatic-reason validation, immutable generation/database binding, SQLite integrity/metadata, and v3 timing normalization are complete. The overall Result remains `PARTIAL` solely because the mandatory 10-minute stop was reached.
- Next actor: `Planner`.
- Next action: record the `EXPECTED_SUCCESSOR_PUBLICATION` decision and the TASK-009 acceptance/timing correction; decide whether the completed evidence is sufficient to close TASK-010 or whether a new bounded Verifier attempt is required. Do not dispatch Coder or create a repair task from this Result.

### Planner Final Disposition - 2026-09-04

- Final verdict: `PASS`; TASK-010 is closed from the existing bounded evidence without another Verifier attempt.
- Budget disposition: the Verifier correctly recorded `PARTIAL` when the 10-minute stop was reached. Planner accepts closure because every decision-bearing criterion had already converged: frozen TASK-009 identity, stable pointer, manual closure, direct-successor closure, automatic reason, immutable generation/database binding, SQLite integrity, timing ownership, and the required next-action classification. No acceptance question remains that justifies another evidence read.
- Lineage decision: `EXPECTED_SUCCESSOR_PUBLICATION`; the current active pointer is explained by one directly chained, contract-valid automatic publication.
- Timing decision: `1,099,862 ms` is service uptime and is not a job-performance datum. The two relevant Worker wall times are `957 ms` and `926 ms`; current overlapping v3 metrics cannot be added into a full phase partition.
- Required correction completed: TASK-009 now evaluates active-pointer agreement at the manual job's publication boundary and permits a later pointer only when a fully closed direct automatic successor proves the transition.
- Follow-up disposition: no production defect task and no repeat verification are created. The missing disjoint phase partition may be addressed only as part of the already planned phase-timing baseline work.

## Final Next

- Actor: Planner
- Action: Align the next standalone External Worker phase-timing baseline task. Do not dispatch Coder or repeat Unity/index validation from TASK-009 or TASK-010.
