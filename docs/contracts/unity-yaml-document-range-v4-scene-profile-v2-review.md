# Unity YAML Document-Range v4 Scene Profile v2 Review

Status: the first profile v2 candidate is rejected for locking. The completed
generated calibration remains valid correctness, performance, lifecycle, and
cleanup evidence, but its resource proposal is not an admissible profile.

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

## 4. Consequences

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
