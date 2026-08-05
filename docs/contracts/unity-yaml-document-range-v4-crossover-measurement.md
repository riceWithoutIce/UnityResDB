# Unity YAML Document-Range v4 Crossover Measurement

Status: `GENERATED MEASUREMENT CONTRACT IMPLEMENTED / FULL RUN OPEN / NON-ADJUDICATING / REPRESENTATIVE READ NOT AUTHORIZED`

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
