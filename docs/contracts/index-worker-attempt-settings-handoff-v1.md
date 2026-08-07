# Index Worker Attempt Settings Handoff v1

Status: `ACCEPTED HANDOFF CONTRACT / REQUEST V2 INTEGRATED / EXECUTION ROUTE NOT CONNECTED / PRODUCTION ACTIVATION NOT AUTHORIZED`

Contract identity:
`resdb-index-worker-attempt-settings-v1`

## Purpose

This contract freezes the immutable settings snapshot transferred from one
Project Service scheduling decision to one Index Worker job. It is the bridge
between the project-local document-range user settings and the Provider's
validated v4 profile. It does not by itself authorize document-range execution.

The historical `resdb-index-worker-request-v1` remains unchanged. Its successor
`resdb-index-worker-request-v2` carries exactly one handoff object; a running
job never re-reads mutable settings to alter an existing attempt.

## Identity

The handoff records these project-scoped user-setting fields:

- settings schema and project UUID;
- configuration source and processing mode;
- activation threshold, target range, and complete-file deadline;
- user-settings configuration hash; and
- settings profile epoch.

It separately carries one complete validated
`unity-yaml-document-range-profile/v4` candidate and that candidate's SHA-256.
The user-settings hash and effective-profile hash are different identities and
must never be copied into, substituted for, or compared as if they were the
same value.

The effective candidate contains the engine-owned planning, resource, batching,
integrity, and reduction fields. The handoff additionally requires its profile
ID and version, target, deadline, supported Provider kind, and activation
threshold to match the pinned user settings.

## Validation

Before a request is written and again before a Worker accepts it, validation
must prove:

- exact handoff and user-settings schemas;
- a lowercase UUID-v4 project identity;
- `reviewed_default` or `project_override` provenance;
- `off`, `automatic`, or `manual_only` mode;
- whole-MiB threshold and target values inside the preview envelope;
- a finite deadline below the engine maximum and a nonnegative safe epoch;
- exact recomputation of the user-settings configuration hash;
- successful strict v4 profile validation and exact effective-profile hash;
- one enabled reviewed Scene Provider profile; and
- equality of the duplicated target, threshold, and deadline bindings.

Any mismatch returns `index_worker_attempt_settings_invalid` before planning or
Parser start. Validation never repairs a hash, clamps a number, changes a mode,
reduces lane count, or selects the ordinary Parser.

## Attempt Pinning

The immutable Worker request owns the snapshot for its full lifetime. A later
settings promotion applies only to a later request. It does not cancel, restart,
or mutate a running job. Every automatic document-range admission, plan,
capacity decision, deadline, terminal result, and detailed receipt produced by
that job must cite the handoff's settings hash, epoch, and effective-profile
hash.

`off` and `manual_only` disable automatic document-range admission. They retain
the validated reviewed profile solely as pinned control evidence; they cannot
be interpreted as permission to start the v4 route.

## Preview Effective Profile

The request-v2 integration composes one immutable preview base profile. It uses
the already exercised generated-probe envelope rather than a new resource
formula:

```text
boundary_search_before_bytes = 4194304
boundary_search_after_bytes  = 4194304
small_tail_bytes             = 16777216
maximum_merged_range_bytes   = target_range_bytes + small_tail_bytes
maximum_process_working_set_bytes = 17179869184
maximum_session_spill_bytes       = 1073741824
worker_batch_target_bytes         = 262144
worker_batch_item_limit           = 4096
per_lane_memory_reservation_bytes = 134217728
coordinator_memory_reservation_bytes = 268435456
integrity_memory_reservation_bytes   = 268435456
reduction_memory_reservation_bytes   = 268435456
```

These are immutable preview composition values, not user settings, production
budgets, or permission to widen the existing outer Worker resource guard.

## Next Slice

Connect automatic mode, Provider admission, planning, integrity/reduction, and
bounded attempt receipts to the pinned request-v2 profile. `off` and
`manual_only` must retain the ordinary route without starting a v4 Parser, and
an admitted v4 attempt must retain its existing no-fallback terminal behavior.
That slice still does not require a representative large-source read.
