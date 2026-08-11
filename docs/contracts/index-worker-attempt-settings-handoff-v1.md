# Index Worker Attempt Settings Handoff v1

Status: `ACCEPTED HANDOFF CONTRACT / RETAINED BY REQUEST V3 / GENERATED EXECUTION ROUTE INTEGRATED / PRODUCTION ACTIVATION NOT AUTHORIZED`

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
`resdb-index-worker-request-v3` retains that exact handoff and additionally pins
the independently versioned production execution profile.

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

## Connected Worker Route

The Worker converts the handoff to one immutable runtime profile before
Manifest work begins. Every structured Unity YAML source then records one
bounded routing decision against that same profile:

- `off` and `manual_only` select the ordinary route before v4 Parser start;
- an automatic source below the threshold or outside an enabled Provider
  capability retains the ordinary route;
- an admitted source completes planning and one session-gated
  integrity/reduction execution before it can emit Facts; and
- a successful reduction crosses the Aggregator boundary as exactly one
  `unity_yaml_v1` Provider attempt, regardless of the internal range count.

An admitted planning, execution, cancellation, cleanup, or Aggregator failure
is terminal for the Worker job. It commits no v4 Facts and never selects the
ordinary Parser as a retry or fallback.

Only admitted sources write detailed
`resdb-index-worker-v4-attempt-receipt-v1` documents. Each document has a hard
256 KiB serialized limit and binds the source/meta/pair identities, all three
settings identities, admission, planning, execution, Aggregator terminal, and
failure state. Ordinary decisions do not create per-file receipt files.

`resdb-index-worker-result-v3` retains the v2 routing fields and carries one fixed-shape
`resdb-index-worker-v4-attempt-summary-v1`. It contains pinned settings
identity, aggregate route/terminal counts, bounded reason counts, and
order-independent decision/receipt-set digests. A published result requires a
complete summary, including one detailed terminal receipt for every admitted
source.

The current Worker still performs its complete Stable Reader source/meta pair
seal before v4 admission. The detailed receipt records that work separately as
`identity_read_bytes`; v4 logical read accounting begins after it. Consequently,
an isolated v4 measurement is not an end-to-end Worker timing measurement.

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

## Generated Validation Closure

The complete external Worker route has been exercised with one bounded 256 MiB
generated Unity YAML source containing two complete documents. The pinned
128 MiB target produced exactly two ranges, two workers, and two concurrent
Parser lanes. One admitted v4 attempt reduced both ranges into one
`unity_yaml_v1` Aggregator attempt and atomically published one immutable
`valid_complete` generation.

The full contract suite passes 78/78. The result-v3 summary, bounded detailed
receipt, source/meta identities, zero-fallback terminal, balanced ownership,
SQLite `integrity_check`, and zero provisional Facts were all verified. The
generated source/meta pair was deletable immediately after Worker exit and left
no large-source residue.

This generated closure is integration evidence, not representative-source
acceptance or a production performance budget. Any representative large-source
read remains a separately notified and approved acceptance step.
