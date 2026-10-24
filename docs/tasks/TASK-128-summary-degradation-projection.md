# TASK-128: Summary degradation projection

## Status

COMPLETE — 2026-10-19; Functional PASS / Evidence WARNING, independent
read-only review complete with zero findings. User authorized the smallest implementation slice derived
from TASK-127. This task preserves the existing detailed snapshot and publication
trust boundaries while adding a compact production projection for degradation
admission.

- Parent task: `TASK-127`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: bounded cross-module API/consumer change with focused
  correctness checks and a separate read-only review.

## Objective

Separate the production degradation-policy input from the detailed
`StagingDatabaseSnapshot` materialization. Add an immutable compact projection
containing exactly the fields required by
`IndexWorkerRuntime.ValidateCandidateDegradationPolicy`, while preserving the
existing detailed snapshot API for diagnostics, tests and publication checks.

This is a structural correctness slice. It does not claim a speedup because the
current production path may still materialize the detailed snapshot until a later
task changes its construction path and measures equivalent work.

## Scope

Allowed implementation files under `Packages/com.rice.unity-resdb/Tools~/`:

- fact-aggregator-poc: `AggregatorDatabase.cs`, `SingleWriterFactAggregator.cs`,
  and one dedicated contract/type file if needed;
- project-service-poc: `IndexWorkerRuntime.cs`, one Harness-only focused contract
  test file or existing adjacent test file, and guarded selector/project wiring
  only as required for the focused check.
- this task card and concise `docs/ROADMAP.md` status.

The implementation may add an immutable `DegradationView`/summary record and a
projection method that derives it from the validated database or existing snapshot.
The production Worker must consume the projection through an explicit API. Keep
the existing `Assets`/`Attempts` detailed collections available and semantically
unchanged for all current callers.

## Constraints

- Preserve candidate status, provisional fact count, asset/attempt values, ordering,
  duplicate handling and fail-closed behavior exactly.
- A missing, malformed, stale, contradictory or incomplete projection must reject
  degraded publication; never infer defaults or silently fall back to an empty list.
- Preserve canonical logical digest bytes, schema branches, publication checks,
  tamper rejection, cancellation and old-active preservation.
- Do not remove Evidence/Edges materialization, merge hash queries, add indexes,
  tune SQLite, change queue/Writer/transaction/concurrency policy, or reuse
  publication proofs.
- Harness-only tests remain excluded from Production. Production must not depend on
  test code or test-only dependencies.
- Preserve all unrelated dirty/untracked state. No reset, clean, stage, commit,
  push, Unity, MCP, BatchMode, real ZT, real project indexing or package delivery.
- No representative performance claim. Any allocation/timing measurement requires
  a separate task and RunId.
- Coder is the sole writer. Verifier is read-only and starts only after a stable
  Coder result; neither role launches Unity or contacts external services.

## Non-goals

No removal of detailed snapshot fields, lazy publication proof reuse, one-pass
hash/materialization traversal, database schema change, object pooling, SQLite or
transaction tuning, or production performance acceptance.

## Acceptance Criteria

- [x] `DegradationView` or equivalent contains only the fields needed by the
  existing degraded-candidate policy, with explicit immutable ownership.
- [x] `IndexWorkerRuntime.ValidateCandidateDegradationPolicy` consumes the new
  projection and preserves all current allow/reject predicates.
- [x] Complete candidates, valid degraded scene-timeout candidates, malformed
  projections, mismatched asset/attempt paths and unexpected failure states are
  covered by focused tests.
- [x] Existing detailed snapshot rows, canonical digest, counts and publication
  behavior remain unchanged in the named adjacent suite.
- [x] Harness and Production graphs build with zero warnings/errors; focused and
  one adjacent suite pass.
- [x] No new performance claim is made; result records the remaining detailed
  materialization and measurement boundary.

## Gate Classification

- Functional hard gates: exact degradation admission/rejection, fail-closed
  projection validation, detailed snapshot/digest compatibility, graph separation.
- External prerequisites and scope: guarded local SDK/build tooling only.
- Evidence warnings: generated fixtures and correctness checks do not establish
  allocation or wall-time improvement.
- Functional verdict: `PASS` (Coder self-checks and independent read-only review)
- Evidence status: `WARNING` (correctness-only generated fixtures)

## Verification

- Focused selector: `focused-summary-degradation-projection` (must be added only
  within this task's guarded Harness/Production wiring).
- Adjacent suite: existing `focused-preparation-writer` or the smallest named
  suite covering candidate degradation and publication semantics; do not run full
  regression by default.
- One bounded executable attempt, first failure/timeout stop, no automatic retry
  or budget reset. Preserve source/build identities, raw transcript and evidence.
- Verifier performs one read-only review of the stable Coder snapshot and does not
  rerun SDK, tests or measurements.

## Result

Coder completed 2026-10-19. Actual execution uses the main session's inherited
model/reasoning without a separate override; the child runtime does not expose an
exact model identifier. This result does not invent a `high` or `max` setting.

Implementation:

- `AggregatorDatabase.cs`: compact immutable `DegradationAssetState`,
  `DegradationAttemptState`, and `DegradationView`; a private constructor and
  owned read-only arrays preserve row order and duplicates without borrowing
  mutable snapshot collections. `StagingDatabaseSnapshot.CreateDegradationView`
  derives a fresh view on each call and rejects missing, malformed, or incomplete
  source collections and contradictory cardinality/state summaries. The view is
  not cached, serialized as a proof, or reused across a publication boundary.
- `IndexWorkerRuntime.cs`: the production Worker explicitly derives the current
  projection and passes it to `ValidateCandidateDegradationPolicy`. Existing
  complete/degraded allow/reject predicates and error codes remain; null or
  malformed projection input fails closed. The request contributes only its
  existing YAML timeout value. RequireCompleteCandidate and publication remain
  unchanged.
- Harness-only `SummaryDegradationProjectionContractTests.cs`, guarded Program
  selector, bounded runner/retention wiring, and explicit Production exclusion.
  `SingleWriterFactAggregator`, schema branches, canonical hash queries,
  Evidence/Edges materialization and publisher implementation were not changed.

One authorized executable attempt:

```text
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-summary-degradation-projection -RunId task128-summary-degradation-projection -HardTimeoutSeconds 600
```

- Total elapsed: **54.995 seconds / 600 seconds**; exit 0, original error none;
  no retry, budget reset, expanded suite, or standalone measurement.
- SDK: 10.0.300. Isolated Harness and Production graphs: **PASS**, each **0
  warnings / 0 errors**; production graph has no Harness dependency. Guarded
  locked restores/builds, source/lock checks, raw transcript, source/build
  identities and SDK command ledger retained.
- Focused primary: **11/11 PASS**. Complete candidate, recorded scene timeout,
  original-policy predicate equivalence, missing/malformed/incomplete input,
  asset/attempt path mismatch, unexpected failures, row ordering/duplicates,
  immutable ownership, fresh uncached projection, exact detailed snapshot/digest/
  database bytes/publication copy compatibility, and compact field shape.
- Named adjacent suite: existing
  `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`, **9/9 PASS**.
  This is the smallest existing named suite for Worker scene-timeout publication,
  non-scene failure, RequireCompleteCandidate, source drift, route ownership and
  complete publication; full preparation/writer regression was not run.
- Persistent environment recorded unchanged; owned generated run cleaned with
  cleanup outcome removed. Pre-existing dirty/untracked state retained.

Evidence root:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task128-summary-degradation-projection/`.
Source snapshot SHA256:
`fb012c33bec9814b87b15dfb7abe31aac0ae1ec876f7cb896cfaa16b78434846`.
Harness assembly SHA256:
`66c1cf6285f9ffbf3d374f59be89d69dd116a9b325f3d24f20452c5f987cbf76`.
Production Sidecar SHA256:
`98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.

Gate: **Functional PASS / Evidence WARNING** from bounded Coder self-checks.
Independent Verifier has not yet reviewed this stable result. No performance,
allocation, Unity, real-project/Full Rebuild, package delivery, installation or
release acceptance is claimed. The current path still materializes the complete
snapshot and creates additional compact rows; changing construction and measuring
equivalent work requires a separate task. No proof reuse was introduced.

Completed: frozen projection/consumer slice and one bounded executable check.
Next actor: Verifier.
Next action: read-only review of stable Coder source/evidence, no SDK or test rerun.

## Verifier Verdict — 2026-10-19

Independent read-only review: **Functional PASS / Evidence WARNING**. Consolidated
findings: **0**; no BLOCKER, P1, P2 or current repair item.

- Stable manifest SHA256:
  `06cf32fa03fb37423e3f63febe5302f57da54159998ed47b617e3018b0e79a5a` at
  `.codex-artifacts/task128-stable-coder-20261019/stable-snapshot.json`.
- All eight frozen source/document entries, ten evidence entries and 380 retained
  source inputs match their recorded identities.
- Private construction, owned arrays and read-only wrappers preserve immutable
  projection ownership, ordering, duplicates and fresh derivation.
- Factory rejects malformed/incomplete inputs; Worker complete/scene-timeout
  predicates, path-set comparison and original policy error codes are preserved.
- Detailed materialization, digest and schema branches are unchanged; original
  SingleWriterFactAggregator and ImmutableGenerationPublisher hashes match.
- Harness/Production isolation and retained logs support zero-warning/error
  builds, 11/11 primary and 9/9 adjacent PASS, one 54.995-second attempt, no retry.
- Review performed no writes, SDK/test/measurement execution or Coder contact.
  Model/reasoning inherited the main session without override; exact runtime model
  identifier and reasoning level were unavailable.

Evidence WARNING: full detailed snapshot construction still precedes the compact
projection. No allocation, speed, Unity, real Full Rebuild or delivery conclusion
is established. No additional review or repair is required for this slice.

## Next

- Completed: implementation, one bounded successful attempt and independent
  read-only review; Functional PASS / Evidence WARNING, no findings.
- Actor: User/Planner.
- Action: consider the next construction-path design slice separately; no further
  implementation, measurement or delivery follows automatically.

Accepted successor direction is prepared in
[TASK-129](TASK-129-direct-candidate-summary.md): directly construct the ordinary
Worker summary/degradation view while preserving explicit detailed inspection and
all publication verification boundaries. Preparation is not an executable result.
