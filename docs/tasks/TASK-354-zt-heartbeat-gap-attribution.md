# TASK-354: ZT pre-Full heartbeat-gap attribution

## Status

`OFFLINE_TRIGGER_ATTRIBUTION_COMPLETE / EDITOR_DELAY_CAUSE_UNRESOLVED` — 2026-11-17.

This task follows the closed Goods baseline review in
[TASK-353](TASK-353-goods-full-baseline-review.md). It explains the recorded gap from
saved evidence and the installed Editor implementation. It does not establish a code
repair, freshness recovery or current live state. No target-project read, Unity/Service/
MCP operation, external chat message, Full, Recovery, runtime process launch or deployment occurred.

## Evidence and version binding

Source snapshot:
[TASK-351 field result](../../.codex-artifacts/task351-zt-real-full-20261117-102149/Result.md),
especially `terminal-files/Library/ResDB/service/external-v1/formal-observation-gap-209aaba2-fd15-4cc2-a508-31f9cbe98db9.json`,
the matching `producer-diagnostic-209aaba2-fd15-4cc2-a508-31f9cbe98db9.json`,
`producer.json`, lifecycle and formal post-run status/query.

[Attribution evidence and source pins](../../.codex-artifacts/task354-zt-heartbeat-gap-attribution-20261117/attribution.json)
bind the selected inputs to the preserved snapshot and release metadata.

The source directory's CSV was later expanded from 163 to 165 entries by adding
`29-pre-handoff-evidence-integrity.json` and `Developer-Handoff.md`. Its current hash is
`63456abdc492c9934388a6d18a1417bb5cfaff7ded3821b0e3c1408933ba5d7c`.
Removing precisely those two CSV rows reconstructs the original bytes and TASK-353 hash
`6ef6dfedb0a9bbfc605308bc0aabedd081a148e2e56b68a0a81c3cda9b65b70f`.
Both CSV snapshots are saved under this task's evidence root; six selected source files
match their pinned hashes. This is a documented manifest expansion, not a silent change
to the TASK-353 snapshot or a new whole-directory integrity claim.

The four TASK-319 Editor source files Heartbeat, Capture, Journal and ProducerDiagnostics
match their release manifest and current repository hashes. Installed-source interpretation
is therefore available for those files. The release is
`dist/0.3.0-preview.1-task319-scope-handover`.

The Service is different: its installed ProjectService DLL hash is
`046e7b0536b87d36e156425581b79517a95696aacbeabd48b0ed666422b3e5f9`.
The saved TASK-319 PDB source binding for FormalBaseObservationStore.cs is
`dae2aa12e3c7c07091467424c6241bb152296b22b78ff0004661c3b3b8f9e850`, while current
source hashes to `7f21e69507838918232ba1343974e1f57df4571dadc0b910b6ff26c9b43a1916`.
The distribution does not include that Service source file. Current Service source is
explanatory context, not an exact installed-source snapshot. Field branch attribution
below comes from the saved product diagnostic itself.

## Reconstructed sequence

All wall times below are UTC on 2026-11-17. Monotonic interval fields are the product's
measures; do not substitute wall timestamps for those intervals.

| Event | Evidence and interpretation |
| --- | --- |
| Prior producer heartbeat | Sequence 39959, observing; updated_utc 02:30:12.9902200 |
| Service first latch, 02:30:18.2031529 | `heartbeat_not_advanced_expired`, sequence delta 0, 5200.054 ms since last observed advance, 5000 ms threshold |
| Service capture at latch | Previous capture interval ~216 ms; sync wait 0.0005 ms, journal lock wait 0.0734 ms, capture-to-check 0.2758 ms |
| Next measured Editor due tick | requested 02:30:21.1539910, diagnostic recorded 02:30:21.1683565; update interval 7777 ms, due interval 8168 ms, successful-heartbeat interval 8159 ms |
| Editor tick work | Previous tick 8 ms, current tick 12 ms; current capture_sync/journal_lock 0 whole ms, head_save 4 ms, producer_save 3 ms, no recorded exception |
| Producer after resumed tick | Sequence 39960, gap, heartbeat saved, capture entry reused; same project/instance/config/producer/queue/session identity as latch |
| Full claim | 02:30:31, approximately 12.8 s after first latch; one-second claim timestamp precision |
| Later captured producer | Sequence 40032, still gap, continuity_revision=2 |

## Supported attribution

1. **The heartbeat callback was not measured entering again for about 7.777 s.**
   In the installed [Heartbeat implementation](../../dist/0.3.0-preview.1-task319-scope-handover/package/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationHeartbeat.cs),
   `EditorApplication.update` invokes Tick; `Diagnostics.Update()` is the first
   statement, before the one-second due throttle. ProducerDiagnostics measures
   `since_previous_update_ms` between these callback-entry observations, not between
   scheduled heartbeat writes. This localizes the long interval before the resumed
   measured heartbeat work; it does not identify the blocking Editor operation.
2. **The observed resumed heartbeat and first-latch capture were short.**
   Their stage/wait measurements do not support an eight-second wait inside those
   measured tick/capture operations. Zero whole-ms fields do not exclude sub-ms waits;
   neither these samples nor the prior 8-ms tick eliminate every unmeasured historical
   pause or disk/scheduler effect.
3. **Service expiration and Editor continuity loss agree.**
   Service saw no advance beyond five seconds. The later Editor Journal heartbeat
   independently checks producer activity with Stopwatch; a late observing tick sets
   continuityLost, and an existing gap remains gap. Ordinary resumed heartbeats cannot
   restore the old epoch's continuity. Sequence advancement to 40032 is not a fresh proof.
4. **This is a pre-claim continuity failure, not evidence of a slow/failed Full.**
   TASK-351's complete published snapshot and bounded stored query remain valid;
   post-run freshness stays `unavailable / observation_gap`. Repeating Full alone does
   not clear the gap under the existing contract.

The [observation/freshness contract](../contracts/formal-base-observation-and-freshness-v1.md)
sets one-second heartbeat, five-second validity, same-epoch gap latching, and explicit
recovery/new-baseline semantics. The observed behavior is consistent with that policy;
this evidence does not establish an implementation deviation requiring a direct patch.

## Unknown cause and repair disposition

The snapshot lacks a main-thread stack or profiler timeline at the pause, correlated
focus/GUI state transitions, and process/system scheduling or suspension records.
It cannot distinguish another Editor callback, GUI/modal interaction, focus throttling,
GC, operating-system suspension/scheduling or a particular script. A single earlier
`is_focused=false` sample is not a causal correlation.

No product code, policy constant or frozen release was changed. In particular:

- Increasing the lease only changes the tolerated blind interval; it does not explain
  or repair the observed callback gap.
- A background thread that writes liveness cannot by itself prove main-thread import
  callback continuity and must not renew freshness using process liveness alone.
- A successful Full or resumed heartbeat cannot silently erase a latched observation gap.

Before changing freshness behavior, define the desired product behavior during ordinary
long Editor pauses: what remains queryable, when fresh proof is withheld, and what
evidence permits recovery. This is a policy/design decision; no new policy is adopted here.
If a specific blocking operation must be fixed, the decisive next evidence is a narrow,
timestamp-correlated Editor main-thread/scheduling capture around a recurrence, with
instrumentation overhead and target version explicit. No live capture was started.

## Verification and closure

Independent Editor and Service reviewers agree on the trigger-level conclusion and its
causal limits. Selected evidence hashes, source/release bindings and timeline/identity
calculations are recorded in attribution.json. Historical TASK-346 describes a different
ResdbTest_0 event and was used only to check terminology; no epochs or evidence are merged.

TASK-354 closes offline trigger attribution only. Specific Editor-delay root cause,
repair, recovered freshness and normal-interaction robustness remain unproven follow-ups.
TASK-351/353 stay closed; TASK-352 is not triggered by this separate continuity finding.
