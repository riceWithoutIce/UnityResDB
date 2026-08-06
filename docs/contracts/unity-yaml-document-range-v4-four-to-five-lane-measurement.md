# Unity YAML Document-Range v4 Four-to-Five Lane Measurement

Status: `GENERATED CONTRACT READY / FORMAL 640 MIB MEASUREMENT NOT EXECUTED / NON-ADJUDICATING / REPRESENTATIVE READ NOT AUTHORIZED`

Contract identity:
`unity-yaml-document-range-v4-four-to-five-lane-measurement/v1`

Matrix identity:
`unity-yaml-document-range-v4-four-to-five-lane-measurement-matrix/v1`

## 1. Purpose

This contract measures the marginal causal effect of increasing automatic v4
parallelism from four to five final ranges on an otherwise identical generated
Unity YAML source:

```text
final_range_count = worker_count = Parser_count
4 -> 5
```

It is an independent measurement identity. It does not reinterpret the
historical calibration decisions, choose a production profile, select an
activation threshold, or decide that either lane count is optimal.

Performance is data, not an acceptance gate. Faster, equal, and slower five-lane
results are all valid measurement outcomes when semantics, safety, telemetry,
and cleanup remain trustworthy.

## 2. Controlled variable

Worker or Parser count is not a configuration field. The treatment is applied
through `target_range_bytes`, and each resulting complete-document range owns
exactly one worker and one independent Parser:

```text
A: target_range_bytes = 167772160 -> exact 4 ranges/workers/Parsers
B: target_range_bytes = 134217728 -> exact 5 ranges/workers/Parsers
```

The generated source is exactly 640 MiB in both treatments. The configuration
objects differ in exactly one serialized execution field:

```text
target_range_bytes
```

All other external conditions are fixed:

```text
boundary_search_before_bytes = 33554432
boundary_search_after_bytes  = 33554432
small_tail_bytes             = 67108864
maximum_merged_range_bytes   = 201326592
worker_batch_target_bytes    = 262144
worker_batch_item_limit      = 4096
complete_file_deadline_ms    = 600000
structural_lane_limit        = 32
```

The shared tail and merged-range values form one valid profile domain for both
targets. They are identical in A and B and are not an experimental axis.

## 3. Causal boundary

Changes caused by the four-to-five treatment are measured consequences, not
uncontrolled variables. They include:

- complete range boundaries and bytes per range;
- one additional worker, Parser, source stream, buffer, and spill ledger;
- planning probes and scheduling overhead;
- Parser overlap and effective CPU use;
- storage, cache, allocation, spill, and Working Set observations; and
- reduction input partition count and reduction duration.

The following remain invariant within each paired observation:

- source bytes, source SHA-256, meta identity, generator seed, and workload;
- Parser, Provider, engine binary, execution code, and complete-file deadline;
- integrity scan, semantic oracle, reduction, all-or-zero commit, and cleanup;
- process environment and output project; and
- pair cache class and measurement instrumentation.

The integrity lane remains one independent full-source lane in both treatments.
It is not part of the `4 -> 5` Parser count.

## 4. Generated matrix

The formal matrix contains two 640 MiB cells. Each cell materializes one source,
and both treatments read that exact source before its generated lease is
released.

| Cell | Documents | Facts and diagnostics | Worker skew |
| --- | --- | --- | ---: |
| `640m_low_density` | variable 1/8/16/32 MiB document targets | 1 reference and 1 diagnostic per document | 0 ms |
| `640m_high_density` | 64 KiB document targets | 8 references and 8 diagnostics per document | 2 ms deterministic |

Source size and workload never change inside a pair. Results from the two cells
remain separate; one workload cannot average away the other.

## 5. Paired order

`A` is `document_range_v4_4_lane`. `B` is
`document_range_v4_5_lane`. Each cell executes:

```text
first_touch: AB
warm:        AB / BA / BA / AB
```

The warm sequence gives each treatment two first-in-pair and two second-in-pair
observations. `first_touch` records order only; the harness does not purge or
claim control of the operating-system file cache.

Every attempt records its actual order, route, final range count, complete-file
deadline, semantic receipt, phase receipt, process receipt, per-lane spill
receipts, source/meta stability, terminal ownership, and shared-data-path wait
receipt.

## 6. Results and statistics

For every warm pair, the primary causal observation is:

```text
five_lane_wall_microseconds / four_lane_wall_microseconds
```

The report preserves all four ratios and their sample count, median, minimum,
maximum, median absolute deviation, and relative span. It also retains each
route's warm wall distribution and all raw attempts.

Phase and resource telemetry supports interpretation but does not replace the
paired result. Relevant observations include planning time, Parser span and
overlap, maximum concurrent Parsers, integrity and reduction time, process CPU,
Working Set, managed allocation volume, process I/O, logical source-read
amplification, and per-lane spill.

No ratio, phase, CPU, memory, I/O, or allocation value is compared with a
performance acceptance threshold. Clearly malformed, non-finite,
contradictory, or missing telemetry makes the measurement invalid rather than
slow.

## 7. Correctness and safety

Successful A and B attempts must produce identical complete semantics and match
the generated oracle: source digest, document and physical-line coverage, Fact
and diagnostic counts, Fact digest, and diagnostic digest.

The following stop the current run:

- source or meta mutation;
- partial Fact or diagnostic commit on failure;
- incomplete terminal ownership, rollback, or generated-source cleanup;
- more than the immutable 32 structural lanes;
- capacity, resource, spill, Working Set, storage, or deadline failure; or
- untrustworthy telemetry.

An ordinary Parser, Provider, planning, route, or semantic-parity failure is
retained as a route failure when safety and telemetry remain valid. A slower
treatment is never a route failure.

## 8. Run states

| State | Meaning |
| --- | --- |
| `measurement_completed` | Both cells completed without route, safety, or telemetry failures. |
| `measurement_completed_with_route_failures` | Both cells were attempted; ordinary route failures were retained. |
| `measurement_aborted_by_safety_guard` | A hard safety condition stopped the run. |
| `measurement_invalid` | Schedule, runner, or telemetry could not support a trustworthy comparison. |

Both completed states are successful measurement outcomes. Neither selects or
activates a profile.

## 9. Storage and commands

Only one generated source is materialized at a time. Storage admission reserves
the source length, 8 GiB of spill space, and 8 GiB of fixed headroom. Release
revalidates source and meta identity and removes the owned generated directory.

Run the compact contract without creating the 640 MiB source:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4FourToFiveLaneMeasurementContract
```

Run the complete generated measurement explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4FourToFiveLaneMeasurement
```

Reports are written below:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/four-to-five-lane-measurement/runs/<run-id>/
```

The CLI and wrapper accept no worker count, Parser count, target range, deadline,
workload, source-size, or attempt-count override.

## 10. Compact checkpoint

Compact generated contract run `20260806T023902234Z` passed `8/8`. On one 20
MiB generated source, it executed all ten scheduled v4 attempts and proved:

- A planned and ran exactly four ranges, workers, and concurrent Parsers;
- B planned and ran exactly five ranges, workers, and concurrent Parsers;
- A and B differed only in `target_range_bytes`;
- every pair produced complete identical semantics from the same source;
- all four warm paired ratios were retained without adjudication; and
- source/meta identity, terminal ownership, resource balance, and generated
  cleanup remained complete.

The compact run did not create or read the 640 MiB formal source. It did not read
a representative source, start Unity, call AssetDatabase, or emit a candidate.

## 11. Authorization boundary

This contract authorizes only the separately invoked generated 640 MiB
measurement after the required pre-execution notification. It does not
authorize a representative Scene read, Unity operation, profile proposal,
activation threshold, production activation, Prefab expansion, publication, or
retry of a historical calibration identity.
