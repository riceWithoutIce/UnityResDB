# Unity YAML Document-Range v4 Scene Profile v2 Calibration Contract

Status: the first formal candidate remains rejected. The second complete formal
run emitted a distinct candidate that passed separate review and is now frozen
as the exact v2 review profile. Its generated entry contract passes. No profile
is production-active, no representative-source read is authorized, and no
Provider expansion is approved.

Contract identity:
`unity-yaml-document-range-v4-scene-profile-v2-calibration/v1`

Matrix identity:
`unity-yaml-document-range-v4-scene-profile-v2-calibration-matrix/v1`

Parent contract:
[Unity YAML Automatic Document-Range Parallelism v4](unity-yaml-document-range-parallelism-v4.md)

## 1. Purpose

Calibrate a second generic Scene profile for the existing v4 engine after the
first locked profile proved incompatible with a GiB-scale source class during
bounded planning. The new calibration must address both independent rejection
causes:

- complete Unity YAML document starts may be sparse near an absolute nominal;
- a target that is appropriate for MiB-scale generated inputs may require more
  than the immutable 32-lane capacity at GiB scale.

The first profile and its one-shot result remain immutable historical evidence.
This work creates a new profile version and hash only after a new generated
matrix passes. It never mutates or retries the first profile.

## 2. Retained v4 invariants

This calibration does not change the v4 execution model:

```text
1 final range = 1 worker = 1 Parser
final_range_count <= 32
```

- `worker_count`, `parser_count`, and the structural lane limit are not
  configuration fields.
- `target_range_bytes` remains an explicit absolute profile value. The runtime
  cannot enlarge it, clamp the resulting lane count, schedule waves, reuse a
  Parser for multiple ranges, or fall back to the ordinary Parser.
- Every cut remains an exact complete Unity YAML document start. Percentages,
  cuts inside a document, source copies, and physical YAML fragments remain
  forbidden.
- Source and meta inputs remain read-only. Every failure commits zero Facts,
  preserves the old active generation, joins all work, and releases all owned
  resources.
- Scene remains the only profile candidate. Prefab and every other Provider
  remain disabled until independently reviewed.

## 3. Generated data boundary

All sources, metadata, runtime output, spill, staging, logs, and reports must be
created below the selected output project's `Library/ResDB`. The runner must
not read `Assets`, `Packages`, another project, a representative source, or a
prior acceptance manifest.

Large generated sources are materialized and consumed one at a time. A source
and all attempt-owned spill or staging must be released before the next large
source is created. Reports retain only generic workload definitions, aggregate
measurements, hashes of generated inputs, and resource receipts; they retain no
source payload.

Before materializing a source, the runner must reserve a bounded generated
storage budget and verify free-space headroom. Insufficient space returns a
blocked generated-calibration result. It cannot silently reduce the source
size, density, candidate grid, or attempt count.

## 4. Planning matrix

Planning is evaluated before expensive end-to-end execution. The matrix uses
real generated files with exact sizes and complete Unity YAML documents.

Required source-size classes:

```text
256 MiB
512 MiB
1024 MiB
2047 MiB
```

Required absolute target candidates:

```text
64 MiB
96 MiB
128 MiB
```

Required Scene activation-threshold candidates:

```text
256 MiB
512 MiB
```

Required absolute before/after boundary-window candidates:

```text
4 MiB
8 MiB
16 MiB
32 MiB
```

Required small-tail candidates are 32 MiB and 64 MiB. For this matrix,
`maximum_merged_range_bytes` is derived as exactly
`target_range_bytes + small_tail_bytes`; no independent or dynamic maximum is
allowed. Required worker batch candidates are 64 KiB/1024 items and
256 KiB/4096 items.

Planning workloads must cover:

- uniform 64 KiB and 1 MiB documents;
- uniform 8 MiB, 16 MiB, and 32 MiB sparse documents;
- alternating dense and sparse documents;
- a boundary positioned at each search limit and deterministic tie positions;
- a document span just inside the selected complete-range limit;
- a span outside every candidate's legal boundary/range limits, which must
  fail closed with zero Parser starts;
- visible short tails and non-mergeable tails; and
- final plans with 31 and 32 ranges plus an explicit 33-range capacity
  rejection.

The planner must report source length, target, planning estimate, every probe,
logical and unique probe bytes, maximum single-probe bytes, final intervals,
range count, and plan identity. A missing legal boundary remains
`parallel_range_plan_failed`; a completed plan above 32 remains
`parallel_capacity_exceeded`. Neither result may trigger tuning or fallback.

## 5. Staged execution matrix

The full target/window Cartesian product is not an execution benchmark.
Candidates advance through these stages:

1. Run planning and capacity gates across the complete Section 4 matrix.
2. Run semantic parity and resource discovery at 256 MiB for every surviving
   target and boundary candidate.
3. Run 1 GiB discovery only for candidates that pass every 256 MiB gate.
4. Run one 2047 MiB first-touch attempt and two warm attempts only for each
   final candidate that passes the earlier stages.

After the 256 MiB hard gates, the runner retains one near-best passing
candidate per target size so all three target classes remain represented at
1 GiB. After the 1 GiB hard gates, it retains one near-best passing candidate
overall for the 2047 MiB final. Near-best means within two percent of the best
geometric warm wall-time ratio in that selection group; ties then prefer fewer
ranges, lower peak Working Set, lower logical read amplification, lower spill,
and lower maximum wall time. Ranking can inspect only candidates that passed
all hard gates in the completed stage, and it cannot rescue a rejected
candidate or bypass a required stage.

Each execution stage compares the v4 result with the existing single-stream
Provider over identical generated bytes. It must cover low and high reference
and diagnostic density, alternating density, deterministic worker skew,
cancellation, deadline, spill pressure, reduction failure, identity drift, and
cleanup. Correctness requires complete Fact, Evidence, diagnostic, coordinate,
document, line, and source-digest parity.

The 31/32/33 capacity cells use bounded lifecycle work and do not require three
full 2047 MiB semantic parses. Fault injection remains generated and must prove
zero partial commit and terminal resource balance for every admitted lane.

## 6. Profile selection

All numeric values remain `OPEN` until the matrix completes. Historical profile
values may appear as grid candidates but cannot be copied into the proposal
without new evidence.

A review candidate must satisfy all of these gates:

- every semantic and identity comparison passes;
- every accepted final plan contains 2 through 32 complete ranges;
- the selected activation threshold is at least twice the selected target, so
  the parallel route is not activated for a nominal one-range workload;
- the 2047 MiB class plans within 32 lanes without changing the target;
- sparse-boundary success and explicit over-limit rejection are both proven;
- all first-touch and warm attempts finish within one fixed complete-file
  deadline with measured headroom;
- per-lane and shared reservations cover measured allocation and Working Set;
- the session spill ceiling covers high-density output with headroom;
- Parser lanes overlap without peer wait or a shared data-path queue; and
- source/meta identities, staging, spill, handles, buffers, tasks, threads, and
  ledgers are clean after repeated success, failure, and cancellation.

Performance is considered only after all hard gates pass. A tie prefers fewer
lanes, lower peak Working Set, lower logical read amplification, lower spill,
and then lower wall time, in that order. Consumer-specific values, machine
identity, source content, and one observed source distribution cannot enter the
tracked proposal.

Allocation counters and Working Set counters have distinct meanings. A worker
thread allocation delta is cumulative churn, not simultaneous residency. It
must remain visible in the report but cannot directly become a per-lane live
reservation that is multiplied by the structural lane limit. The revised
proposal formula derives a conservative per-lane Working Set share from each
successful attempt's complete-process peak and final range count, applies
two-times headroom, and separately retains shared-owner reservations. Capacity
admission must also reject a complete profile process ceiling above the runtime
GC process-memory limit before any worker is created.

The generated execution probe uses a fixed 16 GiB harness-only process ceiling.
This value is not copied into a candidate. If the runtime GC process-memory
limit is smaller, formal calibration fails closed rather than raising the probe
ceiling or weakening the environment gate.

## 7. Outputs and decisions

A passing run may emit one candidate payload using:

```text
profile_id = generated-scene-profile-review-v2
profile_version = 2
```

The candidate must use the existing strict v4 schema and receive a newly
derived configuration hash. It is an unpromoted review artifact, not a
production active profile.

The only matrix decisions are:

- `ready_for_document_range_v4_scene_profile_v2_review`;
- `defer_document_range_v4_scene_profile_v2_no_candidate`; or
- `reject_document_range_v4_scene_profile_v2_calibration`.

A pass permits only profile review. Locking the candidate, generating a new
representative entry contract, reading a representative source, production
activation, and Prefab evaluation are separate explicit decisions. Before any
future large-source read, the operator must receive notice and provide a new
authorization bound to the reviewed profile identity and configuration hash.

The first emitted v2 candidate, configuration hash
`b91275f9b3c0e0747babe6bbc92359362c10345ad14824da4df304aaf4c9b8d6`, was
rejected by the separate
[profile v2 review](unity-yaml-document-range-v4-scene-profile-v2-review.md).
It cannot be locked, edited, retried as the same hash, or used to authorize a
representative source. A later candidate requires a complete formal rerun under
the revised resource formula and report schema.

That rerun completed under report schema
`unity-yaml-document-range-v4-scene-profile-v2-calibration-report-v2` and suite
revision `unity-yaml-document-range-v4-scene-profile-v2-calibration-slice-2`.
It emitted configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.
Separate configuration and resource review approved that exact candidate only
for locking. It is now frozen at
`profiles/unity-yaml-document-range-v4-scene-review-v2.json`, and the generated
entry contract passes against its exact identity and hash. These results do not
authorize representative, production, or Provider-expansion work.

A later one-shot representative attempt rejected that locked profile on
worker-local spill capacity. The post-rejection generated-only closure is
recorded in the
[spill capacity and observability contract](unity-yaml-document-range-v4-spill-capacity-observability.md).
It does not mutate or retry this historical calibration identity.

## 8. Non-goals

This contract does not approve:

- a v5 engine or size-tier profile schema;
- dynamic target calculation from source length;
- a configurable or increased lane limit;
- worker waves, work stealing, shared Parser queues, or Parser reuse;
- source modification, source splitting, copied YAML, or temporary fragments;
- a complete representative-source pre-read or unchanged retry;
- Scene production routing, publication policy changes, or manual fallback;
- Prefab or another Provider; or
- tracked consumer identity, path, source content, or acceptance measurements.
