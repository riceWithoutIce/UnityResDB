# Unity YAML Document-Range v4 Spill Capacity and Observability

Status: `IMPLEMENTED / GENERATED-ONLY PASS / PROFILE RECALIBRATION OPEN`

This slice follows the rejected locked Scene profile v2 attempt. It changes no
source file, production route, manual policy, worker-count limit, or active
profile. It adds a fail-closed spill-capacity surface and sufficient terminal
telemetry to diagnose a worker-local exhaustion even when that worker produces
no completed range result.

## 1. Locked scope

The implementation retains these v4 invariants:

- one final range owns one worker, one Parser, one Provider, one source handle,
  one local batch owner, and one spill ledger;
- the engine-owned structural limit remains 32 lanes;
- the session spill budget is partitioned deterministically across the actual
  final range count by quotient and lower-index remainder;
- workers have no peer wait or shared mutable Parser data path;
- source and meta inputs remain read-only;
- any lane failure cancels and joins every admitted task before disposal;
- failure commits zero Facts and diagnostics, removes owned generated
  artifacts, and preserves the previous active generation; and
- no retry, lane clamp, worker wave, ordinary-Parser fallback, or profile
  mutation is allowed.

## 2. Failure code and initiating failure

A worker-local reservation that would exceed its immutable ledger budget now
returns:

```text
parallel_spill_capacity_exceeded
```

The code is carried through the Provider and worker boundary without being
collapsed to `io_error` or `parallel_worker_execution_failed`. The first
initiating worker remains the primary failure; sibling cancellation and cleanup
events remain secondary receipts.

## 3. Per-lane terminal spill receipt

Every constructed worker emits one immutable spill receipt after join and
disposal, including workers that never complete a range result. The receipt
contains:

```text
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

`attempted` includes the reservation that crossed the limit. `reserved`
includes only successful reservations. `written` advances only after a digest
write completes. Therefore a normal capacity failure satisfies:

```text
attempted_reservation_bytes > reserved_bytes >= written_bytes
attempted_item_count > reserved_item_count >= written_item_count
failed_reservation_count >= 1
exhausted = true
```

Top-level read accounting sums attempted, reserved, and written bytes from all
worker receipts instead of only completed range results. Logical total bytes
still include actual spill writes and replay, not failed reservations.

## 4. Generated-only acceptance

The final generated evidence is:

| Suite | Run | Result |
| --- | --- | --- |
| capacity admission | `20260805T045017646Z` | `14/14` |
| rollback | `20260805T045035598Z` | `12/12` |
| integrity/reduction | `20260805T045743722Z` | `16/16` |
| generated calibration fault matrix | `20260805T045648124Z` | `88/88` |

The integrity/reduction suite proves:

- exact and one-byte-over spill boundaries at 1, 4, 15, and 32 lanes;
- exact attempted/reserved/written and item-count reconciliation;
- one explicit exhausted lane and preserved initiating origin on over-limit;
- separate Fact-density and diagnostic-density hot-lane failures;
- zero partial commit, complete task join/dispose, balanced ownership, source
  and meta immutability, and zero remaining spill or generated artifacts; and
- one 128 MiB generated range with 4096 Facts and 4096 diagnostics, exact
  262144-byte spill accounting, complete Parser/integrity reads, and canonical
  reduction.

The final generated calibration retained all 88 fault passes and returned the
valid performance decision
`defer_document_range_v4_scene_profile_no_generated_crossover`. It did not emit
or approve a new profile. Performance crossover is independent from the spill
failure and cleanup acceptance in this slice.

No representative source or Unity operation was executed.

## 5. Capacity-model finding

The hot-lane fixtures deliberately set the session budget equal to aggregate
spill demand. The single dense lane still exhausts its deterministic local
share while other lanes retain unused capacity. This proves that aggregate
successful spill alone does not bound a worker-local requirement.

The historical proposal formula based on twice the maximum successful total
spill is rejected for any new profile. A future profile must first measure the
maximum successful per-lane spill under the formal generated matrix, apply a
reviewed headroom rule to that per-lane value, and reserve against the immutable
structural lane limit before rounding:

```text
reviewed_per_lane_spill_bytes =
    reviewed_headroom(maximum_successful_per_lane_spill_bytes)

minimum_session_spill_bytes =
    checked(structural_lane_limit * reviewed_per_lane_spill_bytes)
```

The formal matrix must expose both the raw per-lane maximum and every formula
input. The headroom and rounding rule are calibration outputs, not values
derived from the rejected representative attempt.

## 6. Remaining boundary

This slice does not change the rejected 32 MiB profile, lock a replacement, or
authorize another representative read. The next independent slice must:

- introduce a new profile version and configuration hash;
- run the formal generated density, range-size, lane-count, and skew matrix;
- derive and independently review the per-lane spill formula;
- pass semantic, resource, rollback, and performance gates; and
- obtain separate explicit authorization before any representative source is
  opened.

Prefab and all other Provider expansion remain separate work.
