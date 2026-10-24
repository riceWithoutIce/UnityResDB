# TASK-122: Bridge → Queue → Writer structural analysis

## Scope

2026-10-19 基于 TASK-121 的 generated equal-work evidence 做只读源码归因。
本任务不修改代码、不改变 Writer/queue 策略、不启动 Unity 或真实 Full
Rebuild，也不把 synthetic timings 当作代表性性能结论。

## Confirmed structure

- `ProviderAttemptAggregatorBridge.Publish` calls `PublishAsync` for every
  Provider message and synchronously waits for the returned publication task.
  The wait includes queue handoff and scheduler resumption; it is not equal to
  queue-only backpressure.
- `SingleWriterFactAggregator` has one writer loop, one SQLite connection and
  one ordered consumer. Fresh full rebuild collection groups messages into
  bounded transaction batches, but all database mutations still execute on that
  writer boundary.
- `BoundedAggregatorQueue` uses logical slots plus an unbounded channel. The
  logical capacity remains bounded, while `SingleWriter = true` applies to the
  reader; multiple Bridge callers may still contend for slots and writer drain.
- `AggregatorDatabase.WriteBatch` inserts every Fact through the shared
  provisional insert command. `CompleteAttempt` then promotes provisional rows,
  rebuilds source edges and updates coverage within the writer transaction.
- The measured FreshFullRebuild path has producer batching disabled, so the
  `producerGate` is not the observed cause in TASK-121. It remains a separate
  concern for any future producer-batching mode because it serializes producer
  batch construction.

## Evidence alignment

From `task121-provider-scaling-attribution`:

- F1 median wall `7.6852s`; F2 median wall `7.6209s`; end-to-end ratio
  `1.0084`, therefore no accepted speedup signal.
- F2 route cumulative time `2464.6ms` versus route union `1236.3ms`, proving
  real overlap. F1 has no overlap and route cumulative equals union.
- F1 median Bridge publication `425ms` and synchronous wait `338ms`; F2 rises
  to `1244ms` and `1138ms` respectively.
- F1 median backpressure is `10` waits / `430ms`; F2 is `20` waits / `1193ms`.
  Queue high-water remains `16` in both modes, so the extra cost is contention
  and downstream drain interaction rather than a changed configured capacity.
- Writer elapsed remains approximately `2.6s` in both modes. Writer operation
  time is about `2.16s` for F1 and `2.24s` for F2; transaction and commit time
  are comparatively small. This points to serialized command/mutation work and
  drain behavior as the next discriminating surface.

## Strategic direction

Keep the single Writer and ordered database ownership as the correctness
boundary. Improve the handoff and work granularity feeding that boundary before
attempting more route width or multiple Writers. Route overlap is already
functionally available; its benefit is currently hidden by downstream work and
additional producer contention.

## Tactical candidates, in order

1. Remove avoidable Bridge allocation: `ProviderAttemptAggregatorBridge` first
   creates a converted Fact array and `FactBatchInput.Create` copies that array
   again. Prove owned-transfer semantics and queue lifetime before changing it.
2. Measure a bounded Bridge handoff that preserves per-attempt order while
   reducing per-message synchronous waits. Any buffer must retain queue capacity,
   cancellation, terminal ordering and failure join semantics.
3. Attribute Writer operation time by mutation class (`WriteBatch`, terminal
   promotion/edge rebuild, identity and validation) before considering SQLite or
   transaction changes.
4. Revisit queue capacity only after the above attribution. F2 already reaches
   the configured high-water and increases backpressure, so simply raising the
   bound has no demonstrated value.

## Boundary

No optimization is approved by this analysis record. A follow-up implementation
must be separately scoped and must retain the existing single Writer, bounded
queue, per-resource message order, cancellation/join behavior and functional
evidence gates.
