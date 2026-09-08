# Representative Capture Observability v1 Contract

Status: accepted local measurement and control contract for representative
Dataset capture. It does not authorize a real capture, runtime deployment, or
subsequent indexing.

Contract identities:

```text
resdb-representative-capture-status-v1
resdb-representative-capture-result-v1
```

The JSON shapes are defined by
[representative-capture-status-v1.schema.json](representative-capture-status-v1.schema.json)
and
[representative-capture-result-v1.schema.json](representative-capture-result-v1.schema.json).

## 1. Local ownership and publication

One capture uses this project-local layout:

```text
<capture>/
  capture-status.json
  capture-result.json
  dataset/
    manifest.json
    records-by-path.jsonl
```

`dataset/` retains its two-file, create-new, same-volume atomic publication.
The live status is serialized through one writer and atomically replaced. The
terminal result is create-new and immutable. Both documents are canonical
UTF-8 without BOM, contain one trailing LF, reject duplicate and unknown
properties, and have a 64 KiB hard limit. Paths are containment-checked below
the selected project and may not cross a reparse point.

Neither status nor result contains resource paths or content hashes, physical
paths, endpoints, process identity, or user/machine identity. The local
`scope_sha256`, Dataset identity, and Manifest digest are private bindings and
must not be copied into tracked reports.

Status or result publication never makes an incomplete Dataset trustworthy.
Composition requires one strict terminal result whose outcome is
`technical_pass` or `performance_target_missed` and whose scope, Dataset schema,
Dataset identity, and Manifest SHA-256 exactly bind the published Manifest.

## 2. Monotonic phase clock

One monotonic clock supplies all boundaries. Intervals are half-open and a
transition uses the same tick to complete one phase and enter the next. The
ordered phases are:

| Phase | Role | Initial target |
| --- | --- | ---: |
| `pre_inventory` | mixed scope discovery and acceptance sealing | 60 seconds |
| `stable_capture` | production-equivalent candidate | 420 seconds |
| `post_inventory` | acceptance-strengthening candidate | 60 seconds |
| `identity_revalidation` | acceptance-strengthening candidate | 30 seconds |
| `manifest_finalize` | production-equivalent candidate | 25 seconds |
| `atomic_publish` | production-equivalent candidate | 5 seconds |
| `owned_cleanup` | production-equivalent on failure | 120 seconds after cancellation/failure |

On success, all first six phases are complete and `owned_cleanup` is entered
and completed at the final boundary with zero duration. On interruption, the
active phase retains its observed duration and incomplete flag, later content
phases remain unentered with zero duration, and owned cleanup is measured
separately. Cleanup failure leaves its completion flag false.

All durations use monotonic ticks and safe-integer checked arithmetic. Every
snapshot includes `clock_frequency_hz`; `capture_wall_ticks` equals the exact
sum of the seven phase durations. Per-phase diagnostics, counters, CPU, memory,
I/O, and outer command overhead are not added to that sum. Terminal evidence
is written only after timing is sealed, so its own persistence is excluded.

The successful-path target is 600 seconds. A technically valid published
Dataset above that total is `performance_target_missed`, not a correctness
failure. Individual phase misses remain diagnostics and never weaken a safety
gate.

## 3. Progress and counters

Status exposes the current phase, elapsed ticks, completed phase snapshots,
processed records, source/meta bytes read, stable hash passes, final identity
checks, maximum open streams, cancellation observation, Dataset binding, and
terminal state. These counters are non-negative and monotonic.

The source and meta byte counters are based on bytes returned by an actual
content-stream read. Inventory source-prefix bytes are counted even when the
prefix ultimately classifies the source as `opaque`; an inventory `.meta` that
is rejected as oversized before its stream opens contributes zero bytes. The
terminal capture receipt includes both inventory reads and stable capture or
revalidation reads. The legacy Dataset Manifest telemetry keeps its existing
split: source content bytes cover stable capture reads, while meta content bytes
also include inventory fingerprint lengths. This receipt correction does not
change that legacy Dataset descriptor or its digest.

Per-record updates change memory only. Durable status publication occurs at
startup, each phase transition, first cancellation observation, terminal
state, and no more than once per two-second monotonic interval. Periodic writes
are coalesced: one slow write cannot queue timer work or create concurrent
publishers. `heartbeat_sequence` counts successfully published durable
snapshots and is strictly increasing.

## 4. Cancellation and outcomes

The command joins Ctrl+C and one internal 3,600-second deadline into one
cooperative token while preserving the first stable source as
`user_interrupt`, `deadline`, or `external`. The deadline requests cancellation
once; it grants no force-kill, retry, scope reduction, or tuning authority.

Cancellation is observed before each stable source or `.meta` stream, before
Manifest finalization, and before atomic Dataset publication. After the first
observation, no new content stream opens and no not-yet-started finalization or
publication begins. A Dataset already committed before observation is retained;
otherwise only positively owned staging is cleaned.

The terminal outcome is exactly one of:

- `technical_pass`;
- `performance_target_missed`;
- `cancelled`;
- `blocked`; or
- `deferred`.

Completed cancellation cleanup may end `cancelled`. Cleanup failure,
unconfirmed termination, ordinary failure, or missing terminal evidence is
`blocked`. `failed_preserved` is only a blocked detail for a Dataset that was
already atomically committed. Result-write failure must fail the command closed;
the committed Dataset may remain but is not trusted without its immutable
receipt.

## 5. Deterministic validation

Focused fixtures use a fake monotonic clock, manual periodic trigger, captured
writer, injected failures, and event synchronization. They do not wait for real
2-, 600-, or 3,600-second intervals. Coverage includes exact phase sums,
success below and above target, user/deadline cancellation, ordinary failure,
publication race, cleanup success/failure, receipt failure, strict codec and
size rejection, counter monotonicity, durable-write coalescing, and the adjacent
Dataset Manifest fixtures.
