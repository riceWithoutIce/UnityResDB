# TASK-124: Writer operation cost breakdown

## Scope

2026-10-19, following TASK-122 and TASK-123, add optional Writer operation
classification for attribution only. The change records count and elapsed
microseconds for the existing single Writer boundary; it does not change the
Writer loop, queue, transaction policy, database schema, or route scheduling.

## Implementation

`SingleWriterFactAggregator` now classifies database operations as:

- Identity mutations (accept, finalize, replace and remove)
- Target catalog
- Attempt start
- FactBatch
- Attempt complete
- Attempt failed
- Meta/coverage
- Validation

`AggregatorWriterOperationBreakdown` is appended as an optional field to both
runtime and completed-run metrics, so existing positional construction remains
compatible. Existing `WriterOperationCount` and
`WriterOperationMicroseconds` retain their prior success-count and total-time
semantics. The new category counters and timers are recorded in `finally`, so
an operation that throws is still visible in the diagnostic category. Category
times are nested Writer timings and must not be added to end-to-end wall time.
The legacy Writer total also includes `TimedWriterBoundary` transaction
operations, so it is expected to exceed the sum of the mutation categories.
The breakdown is also exposed through `CandidateCostDiagnosticsReceipt` for
generated v2 observations.

## Verification

- Fact Aggregator project build: 0 warnings, 0 errors.
- Project Service project build: 0 warnings, 0 errors.
- `focused-yaml-fact-lifecycle`, run `task124-writer-breakdown`: 16/16 primary
  YAML lifecycle fixtures and 9/9 ordinary single-stream adjacent fixtures
  passed; Harness and Production graphs built without warnings or errors.
- `focused-ordinary-route-concurrency`, run
  `task124-writer-breakdown-concurrency`: all primary, governor,
  meta-coverage and ordinary single-stream cases passed; Harness and Production
  graphs built without warnings or errors.
- `focused-preparation-writer`, run `task124-writer-breakdown-observation`:
  22/22 primary and 9/9 ordinary adjacent cases passed. The emitted evidence
  contains category samples for identity, catalog, attempt, FactBatch,
  terminal, meta/coverage and validation operations.
- `focused-provider-scaling-diagnostic`, run
  `task124-writer-breakdown-scaling`: functional PASS and all adjacent
  concurrency cases passed. In the four measured generated F1/F2 cells,
  validation was about 1.21–1.69 seconds, FactBatch about 0.60–0.74 seconds,
  and AttemptComplete about 0.40–0.47 seconds. The comparison remains
  `Evidence WARNING / INCONCLUSIVE`; the generated workload is too noisy for a
  representative speedup claim.

## Boundary

This step supplies attribution data for the next structural decision. The
current generated sample points to Validation and FactBatch as the largest
classified costs, with AttemptComplete material at a smaller but visible
fraction. That is a direction for follow-up measurement, not yet a tuning
decision. The change does not claim a performance improvement, change
operation granularity, or justify queue, Writer-concurrency, transaction, or
SQLite tuning. Representative Unity and real Full Rebuild gates remain
separate.
