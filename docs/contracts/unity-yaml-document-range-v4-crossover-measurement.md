# Unity YAML Document-Range v4 Crossover Measurement

Status: `GENERATED BASELINE RECORDED / NON-ADJUDICATING / FOUR-TO-FIVE MEASUREMENT CONTRACT READY / REPRESENTATIVE READ NOT AUTHORIZED`

Contract identity:
`unity-yaml-document-range-v4-crossover-measurement/v1`

Matrix identity:
`unity-yaml-document-range-v4-crossover-measurement-matrix/v1`

## 1. Purpose

This contract replaces fail-fast performance adjudication with a generated-only
measurement pass. Its immediate goals are to establish whether the existing
single-stream and document-range v4 routes remain operational across increasing
source sizes and to collect a complete baseline. It does not choose an
activation threshold, emit a profile candidate, or decide whether another
Parser count should be tested.

Historical calibration reports and decisions remain immutable. Results under
this identity do not reinterpret or overwrite either scene-profile calibration
identity.

## 2. Retained hard boundaries

Every attempt retains the existing source identity, full-file integrity,
complete-document range, independent worker/Parser data path, deterministic
reduction, all-or-zero commit, capacity admission, and terminal resource
ownership contracts. The source and meta files are opened read-only and must be
unchanged before their generated lease is released.

The following remain run-stopping safety conditions:

- source or meta mutation;
- a failed attempt exposing non-zero committed Facts or diagnostics;
- incomplete terminal ownership, rollback, generated-source release, or corpus
  cleanup;
- more than the immutable 32 structural lanes;
- capacity, spill, memory/resource, or storage guard failure;
- the fixed 600000 ms complete-file deadline; or
- missing, contradictory, non-finite, or otherwise untrustworthy telemetry.

An ordinary Parser, Provider, semantic-parity, overlap, or route failure is
recorded but does not skip later matrix cells when every safety boundary remains
valid. A slower route is measurement data and is never a failure by itself.

## 3. Fixed generated matrix

The measurement reuses the existing v4 axes:

```text
target_range_bytes              = 134217728
boundary_search_before_bytes    = 33554432
boundary_search_after_bytes     = 33554432
small_tail_bytes                = 33554432
maximum_merged_range_bytes      = 167772160
worker_batch_target_bytes       = 262144
worker_batch_item_limit         = 4096
```

It runs eight cells:

| Source size | Expected lanes | Low-density workload | High-density workload |
| ---: | ---: | --- | --- |
| 256 MiB | 2 | variable 1/8/16/32 MiB documents, 1 reference and 1 diagnostic per document | 64 KiB documents, 8 references and 8 diagnostics per document, 2 ms deterministic worker skew |
| 512 MiB | 4 | same | same |
| 1 GiB | 8 | same | same |
| 2047 MiB | 16 | same | same |

The expected lane count is a measurement assertion. A mismatch is a route
failure unless it exceeds the 32-lane safety limit.

## 4. Paired order

`A` is `single_stream`; `B` is `document_range_v4`. Each cell executes one
ordered first-touch pair followed by four warm pairs:

```text
first_touch: AB
warm:        AB / BA / BA / AB
```

`first_touch` records order only; the harness does not purge or claim control of
the operating-system file cache. The four warm pairs give each route two
first-in-pair and two second-in-pair observations, removing workload type from
route-order selection.

The executor stores every attempt in actual execution order with pair number,
pair order, position, route, cache class, deadline, semantic receipt, phase
receipt, process receipt, lane spill receipts, and lifecycle flags.

## 5. Statistics

For each route, the report preserves every successful warm wall time and its
sample count, median, minimum, maximum, median absolute deviation, and relative
span `(maximum - minimum) / median`.

For each warm pair, the report computes:

```text
document_range_v4_wall / single_stream_wall
```

The four paired ratios receive the same median, minimum, maximum, median
absolute deviation, and relative-span summary. Missing or failed attempts stay
visible in the raw attempt and pair receipts; no value is imputed. No ratio,
median, spread, CPU, memory, allocation, I/O, or phase observation is compared
against a performance acceptance threshold under this identity.

## 6. Run states

The report has exactly four terminal states:

| State | Meaning |
| --- | --- |
| `measurement_completed` | All eight cells completed without route, safety, or telemetry failures. |
| `measurement_completed_with_route_failures` | All eight cells were attempted; one or more ordinary route gates failed, but safety and telemetry remained valid. |
| `measurement_aborted_by_safety_guard` | A hard safety condition stopped the current attempt or prevented the next cell. |
| `measurement_invalid` | The schedule, runner, or telemetry could not support a trustworthy measurement. |

Both completed states are successful measurement outcomes. Performance results,
including substantial regressions, cannot change either state. Safety and
telemetry stops identify the exact cell and retain all evidence collected before
the stop.

## 7. Storage and cleanup

Only one generated source is materialized at a time. Before materialization,
the harness reserves the source length, 8 GiB of spill space, and 8 GiB of fixed
headroom against current free space. Each source has an exclusive generated
lease below the selected output project's `Library/ResDB`; release revalidates
source and meta identity and removes the entire leased directory.

The normal report requires an empty run corpus. The external wrapper has a
four-hour liveness guard by default for the complete matrix. If that guard
expires, it terminates the process, removes only the owned generated run corpus,
and writes an external timeout receipt. Neither the CLI nor the wrapper accepts
a route, Parser count, worker count, target-range, or deadline override.

## 8. Commands and outputs

Run the compact contract without executing the full matrix:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4CrossoverMeasurementContract
```

Run the complete generated measurement explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4CrossoverMeasurement
```

The full JSON and Markdown reports are written below:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/crossover-measurement/runs/<run-id>/
```

The generated corpus is owned below the matching `poc` run root and must be
empty after completion.

## 9. Authorization boundary

This contract and its generated results do not authorize a representative
Scene read, Unity or AssetDatabase operation, profile candidate, activation
threshold, production activation, Prefab expansion, five-Parser experiment, or
retry of historical calibration identities. Those remain separate reviewed
tasks after the baseline is recorded.

The compact generated contract passes 8/8. It executed no full-matrix cell,
representative source, Unity operation, profile candidate, or five-Parser
experiment.

## 10. Recorded generated baseline

Clean generated run `20260805T125507353Z` completed on commit
`18e27cc0ddaf74dc1ca8ff3a99e9244f3cec0d9e` with status
`measurement_completed`. It completed all 8 cells, 80/80 route attempts, and
32/32 warm pairs in `916.607` seconds. Expected and actual lane counts matched
at 2/4/8/16. There were zero route, safety, or telemetry failures.

Warm measurements are recorded below. Route medians are independent medians;
the paired columns are calculated inside each ordered warm pair.

| Cell | Lanes | A median (s) | B median (s) | Paired median | Paired min | Paired max | MAD | Relative span |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `256m_low_density` | 2 | 2.535840 | 2.236846 | 0.881247 | 0.878977 | 0.957894 | 0.002185 | 0.089552 |
| `256m_high_density` | 2 | 3.014784 | 2.532500 | 0.840031 | 0.822531 | 0.856357 | 0.009174 | 0.040268 |
| `512m_low_density` | 4 | 5.107283 | 4.560760 | 0.892226 | 0.767871 | 0.895835 | 0.002844 | 0.143420 |
| `512m_high_density` | 4 | 6.059174 | 5.081399 | 0.835202 | 0.832928 | 0.844659 | 0.001811 | 0.014046 |
| `1g_low_density` | 8 | 10.208046 | 9.170316 | 0.898346 | 0.886478 | 0.914621 | 0.007488 | 0.031328 |
| `1g_high_density` | 8 | 12.064844 | 10.638313 | 0.878877 | 0.877178 | 0.890550 | 0.001564 | 0.015215 |
| `2047m_low_density` | 16 | 20.382485 | 19.303201 | 0.947046 | 0.934222 | 0.982695 | 0.008485 | 0.051184 |
| `2047m_high_density` | 16 | 24.148869 | 22.754292 | 0.941209 | 0.931419 | 1.112576 | 0.009781 | 0.192472 |

The largest cell therefore retains one slower v4 pair instead of averaging it
away. All cell paired medians remain below 1.0, but this identity makes no
activation or Parser-count decision from that observation.

All 80 attempts preserved source/meta identity, terminal ownership, and zero
shared data-path wait. All 40 v4 attempts recorded Parser overlap, expected
maximum concurrency, and one complete spill receipt per lane. Storage passed
9/9, generated-source release passed 8/8, the run corpus was empty, and no
candidate was emitted. Maximum per-attempt Peak Working Set was 1316409344
bytes. Maximum cumulative managed allocation was 8932323728 bytes; it is an
allocation-volume counter, not retained memory. Maximum v4 logical source-read
amplification was 2.468981.

The JSON report SHA-256 is
`868e46535e05c6024267e4e07f67e29d64ef52f448b535218206f079a8ee69eb`.
No representative source, Unity operation, activation-threshold selection, or
five-Parser experiment occurred.

## 11. Subsequent controlled lane-step contract

The baseline varies source size and resulting lane count together, so it cannot
isolate the marginal effect of four versus five lanes. That review is now
governed by the independent
[four-to-five lane measurement](unity-yaml-document-range-v4-four-to-five-lane-measurement.md).
It holds a 640 MiB generated source and workload fixed within each pair and
changes only `target_range_bytes`, producing exact four- and five-range plans.
All downstream scheduling, resource, and timing changes are measured treatment
effects. The new identity remains non-adjudicating and does not reinterpret this
baseline.

The subsequent clean run `20260806T024306816Z` completed both fixed 640 MiB
workloads with exact four/five lanes. Its five/four paired medians were
`1.017763` and `1.016555`. That result is recorded under the subsequent contract
and does not alter this crossover report, identity, samples, or status.
