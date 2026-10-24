# TASK-123: Owned FactBatch transfer at the Provider Bridge

## Scope

2026-10-19, following TASK-122, reduce one avoidable allocation copy at the
Provider → Aggregator Bridge. The change is limited to the already private
`ReferenceFactInput[]` created by the Bridge. Public `FactBatchInput.Create`
continues to copy caller-owned lists. No queue, Writer, transaction, route or
schema behavior changes.

## Implementation

`FactBatchInput.CreateOwned` accepts an array whose ownership is transferred to
the batch and still exposes it through the existing read-only wrapper. The
Bridge uses this overload after `message.Batch.Facts.Select(ConvertFact).ToArray()`.
The prior second `facts.ToArray()` copy is removed. The Bridge caller does not
retain or mutate the transferred array.

## Verification

- Fact Aggregator project build: 0 warnings, 0 errors.
- Project Service project build: 0 warnings, 0 errors.
- `focused-yaml-fact-lifecycle`, run `task123-owned-fact-batch`: 16/16 primary
  YAML lifecycle fixtures and 9/9 ordinary single-stream adjacent fixtures
  passed.
- Production and Harness graphs both built with 0 warnings/errors.
- Existing immutable handoff, exact codec/limits, bridge identity/sequence,
  terminal rejection and Writer sequence fixtures passed.

## Boundary

This proves semantic preservation and removes one known array copy on the Bridge
path. It does not yet prove an end-to-end allocation or wall-time reduction;
those require a separately scoped measurement that includes the Bridge and
Writer path.
