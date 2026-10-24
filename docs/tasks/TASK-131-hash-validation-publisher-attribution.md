# TASK-131: Hash validation publisher attribution

## Status

COMPLETE — 2026-10-20. Functional PASS / Evidence WARNING after independent
read-only review of attempt2. This task follows TASK-130's same-file diagnostic and
targets attribution of the remaining canonical hash, validation and Publisher
Inspect costs. No production optimization or real-project acceptance is included.

- Parent task: `TASK-130`
- Execution mode: subagent
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Reasoning: inherit main session at each dispatch; no separate override.

## Objective and hypothesis

Measure which remaining stages dominate after Summary removed detailed candidate
materialization: validation/target/integrity work, canonical hash traversal and
Publisher fresh Inspect boundaries. Use the same fixed SQLite content for all
comparisons and preserve existing logical results.

Hypothesis: canonical hash and validation now account for more of the candidate
path than Summary projection; Publisher Inspect may add a separate repeated cost.
This is an attribution hypothesis, not a speedup claim.

## Scope

- Reuse TASK-130 fixed SQLite cases (at least 64 and 4096 evidence rows) and its
  existing instrumentation/receipts where possible.
- Attribute canonical hash by existing query/stage boundaries, validation by
  target/integrity/metadata stages, and Publisher by candidate/copy/staging/
  final/old-active/query Inspect stages already emitted by production code.
- Keep Detailed/Summary same-file equivalence and canonical hash execution checks.
- Preserve nested/overlapping timing labels; do not add stage timings into a
  synthetic wall-time total.
- Report generated-input and cold/instrumented limitations explicitly.

## Constraints and non-goals

- No production code change, hash reuse/cache, proof reuse, indexing, concurrency,
  Writer/queue tuning, pooling or API contract change.
- No Unity/MCP, real ZT project, Full Rebuild, package publication/installation,
  device run, stage/commit/push, dirty-state cleanup or AIServer Memory/Wiki.
- No CPU/allocation benchmark, representative throughput or release claim.
- One bounded executable attempt, first failure/timeout stops, no automatic retry;
  preserve prior TASK-130 results and all raw evidence.

## Acceptance criteria

- [x] Same fixed SQLite content is used for every Detailed/Summary comparison.
- [x] Hash, validation and Publisher stages have attributable measurements or an
  explicit unavailable boundary.
- [x] Nested timing semantics and generated-fixture limitations are recorded.
- [x] Result classifies the next strategic bottleneck as supported, inconclusive
  or low-value and recommends one follow-up direction without implementing it.

## Verification

Planned selector: `focused-hash-validation-publisher-attribution`.
Planned RunId: `task131-hash-validation-publisher-attribution`.
Absolute budget: 600 seconds from guarded setup through restore, serial graph
builds, focused checks and one adjacent suite if needed. A stable PASS admits one
independent read-only Verifier; no Verifier reruns tests or measurements.

Attempt 1 (2026-10-19) stopped at the first Harness assertion after both graphs
built cleanly: a test expected the detailed hash parent without the `.snapshot`
suffix. The immutable failure evidence is retained under the first run ID; no
production failure was indicated.

Attempt 2 (2026-10-19), authorized as a narrow Harness-only repair, completed in
39.458 seconds. Harness/Production builds had 0 warnings and 0 errors; both fixed
64-row and 4096-row SQLite cases passed all 5 checks. Detailed/Summary reads
preserved the same logical hash, validation components were attributed, and
Publisher candidate/copy/staging/final/old-active/query Inspect boundaries were
observed. At 64 rows, validation Inspect was 12,556 microseconds, Detailed hash
1,149 and Summary hash 1,046; at 4096 rows they were 57,103, 46,615 and 43,010
microseconds respectively. Query-entry validation was 4,275 microseconds in the
replacement observation. Timings are generated, inclusive nested observations;
they do not establish end-to-end speedup, allocation reduction, or production
SQL CPU cost. Unity/ZT, real Full Rebuild, device and release gates remain open.

Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task131-hash-validation-publisher-attribution-attempt2/`.
Next action: preserve the stable coder snapshot and admit one independent
read-only Verifier; no production optimization follows from this diagnostic.

## Independent Verifier Verdict — 2026-10-20, attempt 2

- Functional PASS / Evidence WARNING; no BLOCKER, P1 or P2 findings. Review
  was read-only, without SDK, tests, measurements or Coder contact. Model and
  reasoning inherited the parent at dispatch without override; exact runtime
  identifiers were not independently exposed.
- Result, source/build manifests and attribution artifact agree on run/repository/
  source identity. All 385 current source inputs match, and their recomputed
  digest is `98f5801e9d3ff0db8f8d2ad4f62f803405931d6e08f176410d5486a26b59d28c`.
  Both graph digests and transcript digest match. Eight SDK ledger entries exit
  successfully with unchanged persistent environment; both builds report zero
  warnings/errors. Attempt2 succeeds in 39.458 seconds, with 5/5 checks.
- Each 64/4096 case reads the same candidate database path, with equal full-file
  bytes before/after and equal Detailed/Summary logical hash. Summary omits detail
  and canonical hashing still executes. Production algorithm source is unchanged
  from TASK-130 attempt2.
- Publisher new/replacement observations retain 4/6 full Inspect calls. The two
  extra replacement calls inspect old-active. Query entry performs separate
  scalar validation and zero full Inspect calls. This corrects the historical
  Result's shorthand "query Inspect". The 4,275 microseconds is query-entry
  total, including 1,536 microseconds database_validation, not pure validation.
- At 4096 rows, reference_evidence_query records 46,001 of 46,615 microseconds
  Detailed hash and 42,485 of 43,010 microseconds Summary hash, approximately
  99% of each hash interval. The stage includes execution, sorting, row reading,
  conversion and hash append; these observations cannot isolate SQLite SQL CPU.
- Target resolution records 23,440 microseconds, with commit 15,401 and update
  7,695 microseconds. Keep this as a separate remaining cost; do not add these
  nested intervals to hash or wall totals.
- Publisher observations use only the 64-row candidate. They establish repeated
  check boundaries, not 4096-row or representative publication cost.
- Provenance warning: no independent stable-coder snapshot manifest was retained;
  build output directories were removed by the recorded owned cleanup. Attribution
  rests on source-inputs, graph manifests, logs, attribution JSON and matching
  current source. Retained build binaries and a separate frozen documentation/
  evidence hash manifest cannot be verified. No rerun is required by this review.

## Final disposition

The supported next direction is bounded responsibility analysis of canonical
reference-evidence traversal: identify execution/sort/read/conversion/append
ownership before selecting an optimization. This does not authorize code changes
or another diagnostic run. Generated inclusive timings establish neither a real
project bottleneck nor end-to-end speedup, allocation reduction, Unity/ZT, Full
Rebuild, device or release acceptance.

Completed: TASK-131 bounded attribution and independent read-only review.
Next actor: User/Planner.
Next action: align the scope of reference-evidence traversal analysis; preserve
the separate target-resolution opportunity and publication evidence limitations.
