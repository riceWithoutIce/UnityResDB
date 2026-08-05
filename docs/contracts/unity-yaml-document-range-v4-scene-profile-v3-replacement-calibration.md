# Unity YAML Document-Range v4 Scene Profile v3 Replacement Calibration

Status: `V2 FORMAL CALIBRATION REJECTED / GENERATED CLEANUP PASS / CANDIDATE NOT EMITTED / REPRESENTATIVE READ NOT AUTHORIZED`

Contract identity:
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2`

Matrix identity:
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v2`

Candidate identity, if every formal gate passes:

```text
profile_id = generated-scene-profile-review-v3
profile_version = 3
```

Parent contracts:

- [Unity YAML Automatic Document-Range Parallelism v4](unity-yaml-document-range-parallelism-v4.md)
- [v4 Spill Capacity and Observability](unity-yaml-document-range-v4-spill-capacity-observability.md)
- [Scene Profile v2 Calibration](unity-yaml-document-range-v4-scene-profile-v2-calibration.md)

## 1. Purpose and historical boundary

This slice calibrates a replacement for the rejected Scene profile v2. It does
not mutate, retry, reinterpret, or reactivate that profile. The following v2
identity remains immutable historical evidence:

```text
profile_id = generated-scene-profile-review-v2
profile_version = 2
configuration_hash = 95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2
```

The profile schema and engine contract remain v4. A new profile version and
hash are required because per-lane spill derivation and reviewed deadline
validation change candidate semantics.

The earlier calibration contract and matrix identities ending in `/v1` remain
immutable historical evidence. Formal run `20260805T101307925Z` retains its
original report schema, `0.95` first-stage performance gate, and reject decision.
The `/v2` identities do not rewrite or reinterpret that report. They change only
the generated-calibration performance policy described below; candidate axes,
execution semantics, spill and deadline formulas, and every non-performance gate
remain unchanged.

## 2. Retained execution invariants

The replacement retains all existing v4 execution and rollback boundaries:

```text
1 final range = 1 worker = 1 Parser = 1 worker-local spill ledger
final_range_count <= 32
```

- The structural lane limit is an engine-owned constant of 32. Worker or Parser
  count is not a configuration field.
- `target_range_bytes` remains absolute. Planning cannot clamp lane count,
  schedule worker waves, reuse a Parser, split inside a YAML document, or fall
  back to the ordinary Parser.
- Source and meta inputs are opened read-only and are never copied, rewritten,
  or physically split.
- Workers have no peer wait or shared mutable Parser, Provider, queue, batch,
  stream, buffer, or spill data path.
- Failure or cancellation joins and disposes all admitted work, commits zero
  Facts and diagnostics, removes owned artifacts, and preserves the previous
  active generation and active profile.
- Scene is the only eligible Provider kind. Prefab and all other Providers
  remain separate review items.

## 3. Generated-only boundary

Contract tests and formal calibration use generated inputs only. Every source,
meta file, spill file, staging entry, marker, log, and report is created below
the selected output project's `Library/ResDB` and is released before the next
large generated source is materialized.

The runner must not read `Assets`, `Packages`, a representative source, a prior
acceptance manifest, or a consumer-specific path. It must not start Unity or
call AssetDatabase. Reports contain only generic workload definitions,
generated identities, aggregate telemetry, and bounded receipts.

Insufficient storage or process capacity blocks the formal run. It cannot
silently reduce source size, lane count, density, skew, attempt count, or any
other matrix axis.

## 4. Required attempt receipt

Every calibration attempt retains a lane receipt for every constructed v4
worker, ordered by `worker_index`. A receipt contains:

```text
worker_index
budget_bytes
attempted_reservation_bytes
reserved_bytes
written_bytes
attempted_item_count
reserved_item_count
written_item_count
failed_reservation_count
exhausted
```

For a successful attempt:

- receipt count equals `final_range_count`;
- worker indexes are unique and cover `0..final_range_count-1`;
- every value is non-negative and `budget_bytes` is positive;
- `attempted_reservation_bytes = reserved_bytes = written_bytes`;
- attempted, reserved, and written item counts are equal;
- `failed_reservation_count = 0` and `exhausted = false`; and
- the sum of lane `written_bytes` equals top-level `spill_write_bytes`.

A selected cell with a missing, duplicate, inconsistent, exhausted, or failed
successful-attempt receipt is a calibration gate failure. It cannot emit a
proposal.

Single-stream baseline attempts carry an empty lane-receipt list and never
contribute to the spill formula.

## 5. Spill matrix

The replacement does not reopen target/window/batch selection. Those axes
passed the prior generated matrix and the representative rejection was a
worker-local spill-capacity failure. The v3 formal run therefore fixes and
revalidates this exact candidate execution axis:

```text
target_range_bytes = 134217728
boundary_search_before_bytes = 33554432
boundary_search_after_bytes = 33554432
small_tail_bytes = 33554432
maximum_merged_range_bytes = 167772160
worker_batch_target_bytes = 262144
worker_batch_item_limit = 4096
candidate_activation_threshold_bytes = 268435456
```

Semantic/performance execution remains staged at 256 MiB, 1 GiB, and 2047 MiB,
with one first-touch and two warm attempts per route. Each stage retains a
low-density variable-document workload and a high-density 64 KiB-document
workload with deterministic worker skew. Passing the earlier stage is required
before the next source is materialized.

Under the `/v2` matrix, both performance conditions are mandatory at every
stage:

```text
each finite positive workload warm_wall_ratio <= 1.00
geometric_mean(all stage workload warm_wall_ratio) <= 0.97
```

The bounds are inclusive. Missing, zero, negative, NaN, or infinite ratios fail
closed. A faster workload cannot average away another workload above `1.00`, and
individually non-regressing workloads cannot override a geometric mean above
`0.97`. The report records each cell ratio, the maximum cell ratio, both limits,
and the geometric mean.

Exact lane-count and hot-lane coverage uses a separate calibration-only axis:

```text
target_range_bytes = 16777216
boundary_search_before_bytes = 4194304
boundary_search_after_bytes = 4194304
small_tail_bytes = 4194304
maximum_merged_range_bytes = 20971520
document_bytes = 65536
```

This axis produces exact 16 MiB, 64 MiB, 240 MiB, and 512 MiB sources for 1,
4, 15, and 32 lanes. It cannot become the candidate's target, boundary, tail,
or batch configuration.

The formal generated matrix must cover successful v4 attempts with exactly 1,
4, 15, and 32 final ranges. For each range count it covers:

- balanced Fact and diagnostic density;
- one Fact-dense lane with the remaining lanes sparse;
- one diagnostic-dense lane with the remaining lanes sparse;
- combined Fact and diagnostic density;
- deterministic worker skew; and
- the hot lane at the first, middle, and final worker index across the matrix.

For every lane count, the four fixed density cells are:

| Class | Sparse lanes | Hot lane | Worker skew |
| --- | --- | --- | ---: |
| `balanced` | 8 Facts + 8 diagnostics/document | none | 0 ms |
| `fact_hot_first` | empty | 128 Facts/document at lane 0 | 2 ms |
| `diagnostic_hot_final` | empty | 128 diagnostics/document at the final lane | 2 ms |
| `combined_hot_middle` | 1 Fact + 1 diagnostic/document | 64 Facts + 64 diagnostics/document at the middle lane | 2 ms |

Each hot cell is materialized with an ordered, non-overlapping absolute byte
segment `[lane_index * target_range_bytes, (lane_index + 1) *
target_range_bytes)`. A generated document uses the segment containing its
starting byte; documents outside every segment use the cell's sparse density.
The generator records the exact expected Fact and diagnostic counts while it
writes documents. Semantic gates compare against those recorded counts and
must not infer a segmented workload as `document_count * global_density`.

The matrix also retains exact-limit and one-byte-over failure cells at 1, 4,
15, and 32 lanes. Failure cells prove the existing
`parallel_spill_capacity_exceeded` origin, zero partial commit, complete
join/dispose, balanced ownership, artifact cleanup, and source/meta stability.
They do not contribute numeric values to the replacement formula.
These capacity-only cells use 32 Facts and 32 diagnostics per 64 KiB document,
so the 1-lane exact and one-byte-over limits both remain above the frozen 256
KiB batch target and inside the valid profile domain. This density does not
replace or contribute to the four resource-observation cells above.

The existing planning, semantic, range-size, density, sparse-boundary, tail,
31/32/33-lane, cancellation, fault, and performance gates remain required. A
formal run must preserve the staged 256 MiB, 1 GiB, and 2047 MiB generated
coverage rather than substituting scaled contract fixtures for final evidence.

## 6. Reviewed per-lane spill formula

Only successful selected v4 attempts contribute. The raw observation is:

```text
maximum_successful_per_lane_spill_bytes =
    max(attempt.lane_spill_receipts[].written_bytes)
```

The reviewed formula inputs are fixed by this matrix identity:

```text
spill_headroom_numerator = 2
spill_headroom_denominator = 1
per_lane_spill_rounding_quantum_bytes = 1048576
structural_lane_limit = 32
```

The candidate values are calculated with checked integer arithmetic:

```text
headroom_per_lane_spill_bytes =
    ceil(maximum_successful_per_lane_spill_bytes * 2 / 1)

reviewed_per_lane_spill_bytes =
    round_up(headroom_per_lane_spill_bytes, 1048576)

minimum_session_spill_bytes =
    checked(32 * reviewed_per_lane_spill_bytes)

maximum_session_spill_bytes = minimum_session_spill_bytes
```

The raw maximum must be positive. Multiplication, ceiling division, or rounding
overflow returns a proposal gate failure and emits no candidate. There is no
post-product rounding and no value may be derived from a failed representative
attempt.

For actual lane counts 1, 4, 15, and 32, deterministic quotient/remainder
partitioning must give every lane at least
`reviewed_per_lane_spill_bytes`. This property is a generated contract gate.

The resource-formula receipt exposes the raw maximum, headroom numerator and
denominator, rounding quantum, reviewed per-lane value, structural lane limit,
checked session value, and the worker index and attempt identity that supplied
the maximum. Top-level total spill remains diagnostic telemetry only.

## 7. Reviewed deadline and engine ceiling

Deadline is a reviewed profile value, not a raw command argument. Only
successful first-touch attempts from the selected formal matrix contribute:

```text
maximum_successful_first_touch_wall_microseconds =
    max(selected successful first-touch attempt wall time)

deadline_headroom_numerator = 4
deadline_headroom_denominator = 1
deadline_rounding_quantum_milliseconds = 5000
minimum_reviewed_deadline_milliseconds = 30000
engine_maximum_deadline_milliseconds = 600000
```

The proposal computes the ceiling-converted millisecond value, applies four
times headroom, rounds up to five seconds, and then applies the 30-second
minimum. Checked overflow or a result above 600000 ms returns
`parallel_profile_invalid` and emits no candidate.

The 600000 ms engine maximum is not configurable. Profile parsing and promotion
must reject zero, negative, overflowed, or above-ceiling values before source
or meta acquisition and before any Parser starts. The previous active profile
remains selected. No retry, deadline clamp, fallback, or alternate timeout is
allowed.

Neither the CLI nor a PowerShell wrapper may accept a bare deadline option.
The historical v3 120-second identity and the separately consumed 600-second
completion-baseline identity remain unchanged.

## 8. Proposal isolation and compatibility

The historical proposal method remains byte-for-byte compatible for its v2
inputs. Its candidate JSON and configuration hash must remain exactly:

```text
95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2
```

Replacement derivation uses a separately named proposal path and the v3
identity. It cannot silently invoke the historical total-spill formula. Report
schemas and suite revisions advance when lane receipts or replacement formula
fields are added, so evidence generated under the earlier identity remains
immutable.

## 9. Generated contract gates

Before a formal calibration can run, scaled generated contract tests must
prove:

- lane-receipt capture and exact reconciliation on success and failure;
- hot-lane maximum selection instead of total-spill selection;
- deterministic headroom, rounding, checked overflow, and zero-maximum
  rejection;
- 1/4/15/32-lane partition coverage at or above the reviewed per-lane value;
- unchanged v2 canonical JSON and configuration hash;
- distinct v3 profile, contract, matrix, report, and candidate identities;
- inclusive `1.00` workload and `0.97` geometric-mean performance limits, with
  independent failure when either condition is violated;
- deadline values at 30000 and 600000 ms accepted, 600001 ms rejected with
  `parallel_profile_invalid` before any Parser starts;
- old active profile retention on every invalid replacement;
- no CLI deadline option; and
- generic report content with no consumer name, source path, or source payload.

These tests may use compact generated files. They are not the formal
calibration and cannot freeze a candidate.

The spill-receipt and replacement-formula implementation checkpoint passed:

| Suite | Run | Result |
| --- | --- | --- |
| profile v3 replacement | `20260805T081515765Z` | `9/9` |
| historical profile v2 matrix | `20260805T081600001Z` | `13/13` |
| v4 capacity admission | `20260805T081600002Z` | `14/14` |

The replacement suite used one compact generated source to prove that every
real v4 admission worker reaches the calibration attempt as an ordered,
reconciled lane spill receipt. It also proved hot-lane selection, headroom then
rounding, 1/4/15/32-lane partition coverage, malformed/zero receipt rejection,
checked overflow, and the unchanged v2 hash and historical proposal formula.
The generated source was released after the fixture. No representative source
or Unity operation was executed, and no profile candidate was emitted.

The suite decision is
`ready_for_document_range_v4_scene_profile_v3_deadline_gate`. It does not close
the deadline-validation or formal-calibration boundaries below.

The subsequent deadline-gate checkpoint passed:

| Suite | Run | Result |
| --- | --- | --- |
| profile v3 replacement plus deadline | `20260805T083000001Z` | `12/12` |
| v4 profile schema and promotion | `20260805T083000002Z` | `11/11` |
| profile v3 replacement plus formal matrix | `20260805T085000001Z` | `14/14` |

The profile codec and JSON Schema now share the non-configurable 600000 ms
engine maximum. The replacement formula proves the 30000 ms minimum, 5000 ms
rounding, exact 600000 ms boundary, above-ceiling rejection, and checked
deadline overflow. Profile promotion accepts 600000 ms and rejects 600001 ms
with `parallel_profile_invalid`, retaining the previous active epoch and hash
with zero Parser, source-attempt, or fallback activity. The command surface
rejects a raw deadline argument.

The resulting decision is
`ready_for_document_range_v4_scene_profile_v3_formal_calibration_implementation`.
This closes only the compact generated contract. The formal matrix had not run
at this checkpoint and no profile candidate had been emitted.

The 14/14 matrix checkpoint additionally freezes the candidate axis, staged
dependencies, all 16 lane/density/skew cells, and their absolute source-size
arithmetic. It materialized no formal large source; runner implementation and
formal execution remained open at this checkpoint.

The subsequent formal-harness implementation checkpoint passes 17/17. It adds
ordered absolute-byte density segments, exact generated Fact/diagnostic oracles,
the fixed 12-workload planning review, the 88-case fault gate, all 16 spill
density cells, four exact/one-byte-over capacity pairs, the dependent three-stage
execution, and the separately named v3 report and candidate outputs. This
checkpoint used only compact generated input; the formal 256 MiB through 2047
MiB run remained open and no candidate had been emitted.

The first harness execution, `20260805T095830266Z`, stopped before staged
Parser execution because the 1-lane balanced spill observation was smaller
than the frozen batch target and therefore could not form a valid profile-level
exact-limit fixture. All 13 materialized sources were unchanged and released.
The capacity-only workload was separated at 32 Facts plus 32 diagnostics per
document and covered by the 17/17 compact checkpoint above; the stopped run is
implementation evidence, not a calibration result.

The formal fail-fast calibration then completed on clean commit
`8711469d4caaabe44f436d6dc4747a21620ddea8`:

| Run | Planning | Fault | Density | Capacity | Source release | Decision |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `20260805T101307925Z` | 12/12 | 88/88 | 16/16 | 4/4 | 34/34 | `reject_document_range_v4_scene_profile_v3_calibration` |

The fail-fast run completed in `327.912` seconds and left its generated corpus
empty.

The 1/4/15/32-lane exact session-spill limits were 524288, 2097152,
7864320, and 16777216 bytes, and every exact-minus-one attempt failed with
`parallel_spill_capacity_exceeded`, zero committed Facts and diagnostics, and
balanced cleanup. The largest successful resource-observation lane wrote
1048576 bytes. These observations remain non-candidate evidence.

Under the historical `/v1` matrix, at `semantic_256m`, the low-density warm
ratio was `0.9649740076975385`
and the high-density warm ratio was `0.9530193500153544`. Their geometric mean
was `0.958978050633913`, above the frozen `0.95` activation-threshold gate.
Every workload-local semantic and resource gate passed, but the stage-level
performance gate failed. The dependency contract therefore did not materialize
the 1 GiB or 2047 MiB execution stages. No replacement candidate, canonical
JSON, configuration hash, reviewed deadline, profile activation, representative
source read, or Unity execution occurred. An independent fifth-Parser experiment
remains not reached.

That historical result motivated the separately versioned `/v2` acceptance
policy. The measured workloads were individually non-regressing and their
geometric mean was below `0.97`, but those facts do not retroactively change the
`/v1` decision. Only a new clean formal run could determine the `/v2` decision.

The `/v2` compact policy checkpoint `20260805T104750607Z` passed `18/18`.
It freezes contract report schema
`unity-yaml-document-range-v4-scene-profile-v3-replacement-contract-report-v4`,
formal report schema
`unity-yaml-document-range-v4-scene-profile-v3-calibration-report-v2`, and both
performance limits. Its policy fixture proves that an individual ratio above
`1.00` fails even when the geometric mean is below `0.97`, while a geometric
mean above `0.97` fails even when every individual ratio is at or below `1.00`.
The compact run read no representative source, started no Unity operation, and
emitted no candidate.

The clean `/v2` formal calibration then completed on commit
`adbaa921c28ac962ef83712c60cdfea7299ad952`:

| Run | Planning | Fault | Density | Capacity | Source release | Decision |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `20260805T105039279Z` | 12/12 | 88/88 | 16/16 | 4/4 | 34/34 | `reject_document_range_v4_scene_profile_v3_calibration` |

The run completed in `353.419` seconds with clean source state. At
`semantic_256m`, the low-density workload ratio was `1.1362955965484978` and
the high-density workload ratio was `0.8743353306588009`. The maximum workload
ratio therefore exceeded `1.00`, and their geometric mean
`0.9967464001110664` exceeded `0.97`. The stage recorded both
`profile_v3_semantic_256m_low_density:workload_performance_regression` and
`stage_geometric_mean_performance_regression`.

The dependency boundary did not materialize the 1 GiB or 2047 MiB execution
stages. All 34 generated sources were unchanged and released, the fault corpus
was released, and the run corpus was empty. No candidate, canonical JSON,
configuration hash, profile activation, representative source read, or Unity
operation occurred. The JSON report SHA-256 is
`b44d66b8edbccd6dfe8bdb2080e45862c0f0cb7fcf1eec9897b4c385958da513`.
The `/v2` identity is rejected evidence and is not retried or tuned in place;
an independent fifth-Parser experiment remains not reached.

## 10. Formal outputs and authorization boundary

A complete formal generated run may emit a review candidate only when every
semantic, planning, capacity, spill, memory, deadline, performance, rollback,
identity, and cleanup gate passes. The report must bind its source commit,
source state, contract identity, matrix identity, candidate identity, canonical
JSON, configuration hash, and every formula input.

A pass permits only independent review of that exact candidate. It does not
lock or activate the profile, publish a generation, read a representative
source, retry a consumed attempt, start Unity, or expand Provider coverage.

Before any representative Scene is opened, the exact reviewed profile version
and configuration hash require a separate explicit authorization. Until then,
the rejected v2 profile remains historical evidence and the production/manual
policies remain unchanged.
