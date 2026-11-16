# TASK-346: observation gap attribution card

## Status

`COMPLETE_FOR_OFFLINE_ATTRIBUTION` / `PASS_LOCAL_ONLY`. Offline evidence supports a concrete first-latch branch and same-epoch latched continuity, but does not independently time-correlate TASK-345's `require_fresh` rejection or prove recovery/freshness.

## Execution profiles

- Execution mode: offline evidence attribution only; no Unity, Service, MCP, process start, retry, reconnect, or endpoint switch.
- Coder: `resdb.coder.standard`; Verifier: not dispatched.
- Model: `gpt-6.1-sol`; reasoning level inherited/unknown.
- Only this task card and the engineering plan were written. Product source/config/resource/package/manifest and现场 evidence were not modified.

## Evidence and attribution

1. Exact first-latch record: `G:\RiceProgram\Test\ResdbTest\ResdbTest_0\Library\ResDB\service\external-v1\formal-observation-gap-c808f16c-0b73-4d5e-807d-7d2162d4ab1b.json`. Fields: `schema=resdb-formal-base-gap-diagnostic-v2`, `first_latch=true`, `recorded_utc=2026-11-13T03:33:26.666Z`, `stage=heartbeat_interval`, `reason=heartbeat_interval_exceeded`, `producer_epoch=c808f16c-0b73-4d5e-807d-7d2162d4ab1b`, `queue_epoch=91747c03-d5e4-4f9d-8b81-5d17a55af9bc`, `seq=2291`, previous/current `producer_state=observing`, `heartbeat_sequence_delta=0`, `since_previous_advance_ms=5117.2658`, `threshold_ms=5000`, `service_process_id=37296`; lock waits were approximately 0.1 ms.
2. Matching producer diagnostic: `G:\RiceProgram\Test\ResdbTest\ResdbTest_0\Library\ResDB\control\formal-base-observation-v1\producer-diagnostic-c808f16c-0b73-4d5e-807d-7d2162d4ab1b.json`. Fields: `recorded=2026-11-13T03:33:27Z`, `current state=gap`, `previous=observing`, `heartbeat_saved=gap:2292`, `threshold=5000ms`, `since previous due=5778ms`, `success=5763ms`, `tick=23ms`, and no exception. Together these support the concrete heartbeat interval first-latch branch.
3. Current `G:\RiceProgram\Test\ResdbTest\ResdbTest_0\Library\ResDB\control\formal-base-observation-v1\producer.json` has the same project/instance/config, `producer_epoch=c808f16c-0b73-4d5e-807d-7d2162d4ab1b`, `queue_epoch=91747c03-d5e4-4f9d-8b81-5d17a55af9bc`, `state=gap`, and `continuity_revision=2` with a current heartbeat sequence. This supports same-epoch latched continuity only; it is not live proof of TASK-345's temporal cause.
4. Current `...\service\external-v1\service-owner.json` identifies the same project/instance, PID `37296`, and active lease. Same-time project-service status is `idle`, `worker_phase=none`, `dirty=false`, `last_error` empty, `active_generation=d445e1a3...`, `unity_update_state=unavailable`. These establish owner/status identity only, not freshness.
5. `...\epochs\91747c03-d5e4-4f9d-8b81-5d17a55af9bc\head.json` exists with `high_watermark=0` and an all-zero `chain_sha256`; this record alone does not establish root cause.
6. The same-epoch historical `formal-observation-lock-contention-c808f16c-0b73-4d5e-807d-7d2162d4ab1b` record (`journal_lock_busy`, `IOException`) is later history and does not overwrite the `first_latch` heartbeat record. Other epoch files (`e508...`, `404...`, `97...`, `ac9...`) remain separate historical events and are not merged.

## Result and boundaries

The exact gap record plus matching producer diagnostic support `stage=heartbeat_interval` / `reason=heartbeat_interval_exceeded` as the concrete first-latch branch. Current same-epoch `state=gap` supports latched continuity. TASK-345's `require_fresh` rejection is not independently time-correlated to this latch, and no live recovery or fresh proof was obtained.

Explicit unknowns: current temporal causal link; whether the service/producer was later restarted or recovered; before/after query proof; and source-to-DB completeness. Offline evidence does not authorize Recovery/Full or maintenance. Preserve TASK-343, TASK-344, and TASK-345 conclusions.

## Next

Obtain separate authorization for Recovery/Full or live diagnostics. Do not retry or reconnect under this card.
