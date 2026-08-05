# Unity YAML Document-Range v4 Scene Profile v2 Review

Status: the first profile v2 candidate remains rejected. The second complete
formal calibration candidate passed independent configuration and resource
review and was frozen as the exact v2 review profile. Its generated entry
contract passed, but the single authorized representative-source attempt has
now rejected the locked profile. Production Scene routing remains disabled and
the existing manual policy remains unchanged.

Reviewed calibration identity:

```text
report_schema = unity-yaml-document-range-v4-scene-profile-v2-calibration-report-v1
suite_revision = unity-yaml-document-range-v4-scene-profile-v2-calibration-slice-1
profile_id = generated-scene-profile-review-v2
profile_version = 2
configuration_hash = b91275f9b3c0e0747babe6bbc92359362c10345ad14824da4df304aaf4c9b8d6
```

Review decision:

```text
reject_document_range_v4_scene_profile_v2_candidate_resource_formula
```

## 1. Passing review gates

The candidate retained the exact v2 identity, the Scene-only Provider boundary,
the 256 MiB activation threshold, the 128 MiB absolute target, the 16 MiB
before/after boundary windows, the 64 MiB tail, the 192 MiB merged-range limit,
the 256 KiB/4096-item batch, the 80-second deadline, and the 32 MiB spill
ceiling emitted by the completed matrix. The matrix passed planning, semantic
parity, fault, storage, source-release, deadline, spill, and terminal cleanup
gates. No representative source or Unity execution contributed to the review.

## 2. Rejection reason

The proposal used `GC.GetAllocatedBytesForCurrentThread` deltas as the worker
resource input. That counter is cumulative allocation churn over a worker
lifetime; it is not a simultaneous live-memory or Working Set peak. The
proposal doubled the largest worker delta to 1008 MiB per lane, multiplied it
by the immutable 32-lane limit, added 924 MiB of reduction reservation and the
other shared owners, and then raised the process Working Set ceiling to
36,171,677,696 bytes.

The calibration report recorded a maximum observed Working Set of
1,305,665,536 bytes and a process GC memory limit of 34,273,910,784 bytes. The
proposed 36,171,677,696-byte runtime guard exceeds that limit. Before this
review, capacity admission compared only the current Working Set plus logical
reservations with the profile ceiling; it did not independently reject a
profile ceiling above the process memory limit. The candidate could therefore
pass its profile-authored comparison while the runtime guard remained above
the environment limit that can terminate allocation first.

This is a fail-closed review rejection. The values cannot be silently lowered,
the candidate hash cannot be edited or reused, and the generated pass cannot
be reclassified as a locked profile.

## 3. Required formula revision

Future proposal generation separates allocation churn from simultaneous
residency. For each successful selected attempt:

```text
per_lane_working_set_share_bytes =
    ceil(peak_working_set_bytes / final_range_count)

maximum_per_lane_working_set_share_bytes =
    max(per_lane_working_set_share_bytes)

per_lane_memory_reservation_bytes = round_up_1_mib(
    max(2 * maximum_per_lane_working_set_share_bytes,
        64_kib_engine_buffer + worker_batch_target_bytes))
```

Worker allocation deltas remain reported as cumulative churn evidence but do
not directly set a multiplied live-memory reservation. Shared-owner allocation
reservations remain explicit and are not multiplied by lane count. The process
ceiling continues to include maximum observed Working Set plus all 32 logical
lane reservations and shared reservations, rounded up to 64 MiB.

Capacity admission additionally requires the complete profile process ceiling
to be no greater than the runtime's observed GC process-memory limit. An
unavailable or non-positive limit fails before any worker context or Parser is
created. This environment gate is not a configurable profile field and cannot
be bypassed by changing the source, lane count, or fallback route.

The generated execution probe now uses a fixed 16 GiB harness-only ceiling so
the calibration path itself exercises the environment gate. That value is not
a candidate default and cannot be raised when a runtime limit is smaller.

## 4. First review consequences

At the first review checkpoint:

- No profile v2 JSON is added below `docs/contracts/profiles`.
- The immutable v1 profile, lock, rejection result, and attempt marker remain
  unchanged.
- Scene routing, production activation, Prefab expansion, and publication
  policy remain unchanged.
- No new representative-source authorization exists.
- A new formal generated calibration must run with the revised formula and
  report schema before another profile v2 identity or hash can enter review.
- Any future large-source read still requires advance notice and a new explicit
  authorization bound to the newly reviewed identity and hash.

## 5. Second calibration identity

The revised formal calibration completed with:

```text
report_schema = unity-yaml-document-range-v4-scene-profile-v2-calibration-report-v2
suite_revision = unity-yaml-document-range-v4-scene-profile-v2-calibration-slice-2
profile_id = generated-scene-profile-review-v2
profile_version = 2
configuration_hash = 95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2
```

The candidate canonical JSON independently reproduces the recorded
configuration hash. It is distinct from the rejected candidate and does not
edit, retry, or reinterpret that historical hash.

Review decision:

```text
approve_document_range_v4_scene_profile_v2_candidate_for_locking
```

## 6. Second candidate review

The report completed from a clean source state with 288 frozen planning cells,
230 expected passing plans, and 10 surviving axes. Planning created no workers,
Parsers, source copies, YAML fragments, or fallbacks, and every probe-buffer
rent had a matching return. The staged generated execution passed 20/20
semantic candidates at 256 MiB, 3/3 discovery candidates at 1 GiB, and the
single final candidate at 2047 MiB. Promotion remained bounded at 3, then 1,
then 1 candidate. The final promoted candidate recorded a 0.9141 geometric
mean warm wall ratio relative to the accepted single-stream baseline.

All 20 storage reservations passed, all 18 generated sources were unchanged
and released, and all 88 bounded fault cases passed. The 32-lane case
succeeded, the 33-lane case returned `parallel_capacity_exceeded` before any
Parser start, and the competing session returned `parallel_session_busy`.
Every created task was joined and all real handles, tasks, buffers, Parsers,
staging entries, spill files, and generated fault artifacts were released.

The reviewed resource inputs are:

```text
maximum_observed_working_set_bytes = 1403469824
maximum_per_lane_working_set_share_bytes = 123564032
per_lane_memory_reservation_bytes = 247463936
coordinator_memory_reservation_bytes = 15728640
integrity_memory_reservation_bytes = 1048576
reduction_memory_reservation_bytes = 968884224
maximum_process_working_set_bytes = 10334765056
runtime_gc_process_memory_limit_bytes = 34273910784
calibration_harness_ceiling_bytes = 17179869184
```

The per-lane reservation is exactly the two-times Working Set share rounded up
to 1 MiB. The maximum observed Working Set, all 32 per-lane reservations, and
the three shared-owner reservations total 10,307,977,216 bytes before rounding;
rounding to 64 MiB produces the candidate's 10,334,765,056-byte process
ceiling. That ceiling is below both the fixed 16 GiB calibration ceiling and
the recorded GC process-memory limit. The 528,085,432-byte maximum worker
allocation delta remains visible as cumulative churn telemetry and is not
multiplied as simultaneous residency.

The candidate retains a 256 MiB Scene activation threshold, 128 MiB target
ranges, 32 MiB before/after boundary windows, a 32 MiB small-tail threshold,
a 160 MiB merged-range limit, an 80-second complete-file deadline, a 32 MiB
session spill ceiling, and a 256 KiB/4096-item worker batch. No concurrency
count is configurable or stored in the profile.

## 7. Approval boundary

This review approves freezing only the exact second candidate identity and
configuration hash as a new locked review profile. The lock must remain
process-local to generated or explicitly authorized adjudication and must
reject any semantic change.

This decision does not authorize a representative source read, reuse the old
attempt marker, activate production Scene routing, enable Prefab or another
Provider, change fallback behavior, publish a generation, or start Unity. A
future representative-source entry must first bind its generated contract and
one-shot authorization to the exact new profile identity and hash. The v1
profile, its rejection result, and its attempt marker remain immutable.

## 8. Lock result

The approved candidate is frozen without semantic changes at:

```text
docs/contracts/profiles/unity-yaml-document-range-v4-scene-review-v2.json
```

The current lock accepts only profile `generated-scene-profile-review-v2`,
version `2`, and configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.
It rejects the historical v1 profile and any changed v2 payload. Promotion is
fresh and process-local to generated or explicitly authorized adjudication.

The generated v2 entry contract passes 6/6 fixtures. Its largest generated
fixture selects four exact ranges, starts four independent workers and Parsers,
verifies complete Parser and integrity coverage, commits deterministic Facts,
and releases all resources. The locked-digest drift fixture starts two Parsers,
returns `locked_source_digest_mismatch`, commits zero Facts, and releases all
resources. Threshold rejection, independent-verification drift, exact
acknowledgement, tamper rejection, and atomic marker ownership also pass.

Any formal marker uses schema
`unity-yaml-document-range-v4-locked-attempt-v2` and a filename containing the
complete profile version and configuration hash. The old v1
`locked-attempt.json` is not read, replaced, renamed, or removed. The formal
runner additionally requires the expected v2 configuration hash as an explicit
command input. The generated contract does not create the formal v2 marker,
execute a Maximum Scene, or broaden any activation boundary.

## 9. One-shot representative result

The separately authorized representative attempt used the exact locked profile
identity and configuration hash. Evidence identity, source/meta locks, bounded
prefix classification, Provider admission, and planning all passed. Planning
created 15 complete-document ranges and admitted exactly 15 workers and 15
independent Parsers. All 15 Parsers started, maximum concurrent Parser lanes was
15, and the receipt recorded zero peer waits and zero shared data-path queues or
locks.

The attempt then failed before any worker completed. Worker 8 was the primary
failure origin and reported `io_error` with the detail `The worker-local spill
reservation is exhausted.` The 32 MiB session spill ceiling had been divided
deterministically across the 15 worker-local ledgers. Sibling lanes and the
integrity lane then observed bounded cancellation. No range receipt, reduction,
or commit completed, and zero Facts were published.

This was not a deadline or process-memory rejection. The attempt ended after
13,722 ms against the locked 80-second deadline. Internally sampled peak Working
Set was 444,067,840 bytes and the outer process guard observed 485,269,504 bytes,
both well below the 10,334,765,056-byte profile ceiling. These partial-attempt
numbers do not establish complete-file performance because the spill failure
stopped all lanes before completion.

Rollback completed. All 15 workers were joined and disposed, worker, session,
and integrity resource ledgers were balanced, generated artifacts were removed,
the previous active generation was preserved, and cleanup reported zero errors
and zero outstanding artifacts. Source and meta identities remained stable. The
historical v1 marker remained unchanged, and the new profile/hash-bound v2
marker now records the consumed one-shot attempt.

Review decision:

```text
reject_document_range_v4_scene_profile_v2
```

## 10. Representative decision consequences

- The locked profile v2 is rejected for production Scene activation and cannot
  be retried with the same identity or configuration hash.
- The generated calibration and entry results remain valid generated evidence,
  but they did not bound representative worker-local spill demand and cannot be
  reinterpreted as a representative pass.
- The 32 MiB spill ceiling cannot be raised from this single failure, and the
  worker count, target range, deadline, or memory ceiling cannot be tuned for a
  retry.
- No Parser fallback, ordinary-route fallback, lane clamp, partial publication,
  Prefab expansion, or automatic manual-mode transition is authorized.
- Existing production and manual policies remain unchanged.

## 11. Spill-capacity slice result

The required generated-only slice is complete under the
[spill capacity and observability contract](unity-yaml-document-range-v4-spill-capacity-observability.md).
It now retains each lane's budget, attempted/successful reservation, actual
write, item counts, failed reservation count, exhausted state, and initiating
origin even when no range receipt completes. Exhaustion returns
`parallel_spill_capacity_exceeded` rather than `io_error`.

Generated acceptance covers exact and one-byte-over boundaries at 1, 4, 15,
and 32 lanes, independent Fact-density and diagnostic-density hot lanes, and
one 128 MiB generated range with exact high-density spill accounting. Every
expected failure commits zero Facts and diagnostics, joins and disposes all
tasks, removes spill/generated artifacts, balances ownership, and preserves the
source, meta, and prior active-generation boundaries. The exhaustive generated
fault matrix remains 88/88.

The hot-lane evidence also rejects the historical total-spill proposal formula
for any replacement profile: aggregate demand can fit while a single local
share exhausts. A later profile must use a reviewed successful per-lane maximum
and the immutable structural lane limit, then receive a new version and
configuration hash through a separate formal generated calibration and
independent resource review.

This result does not raise the rejected 32 MiB value, emit or lock a replacement
profile, authorize another representative-source read, change production or
manual policy, or expand to Prefab. The consumed v2 attempt remains immutable
and cannot be retried.
