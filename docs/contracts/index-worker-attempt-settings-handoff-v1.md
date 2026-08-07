# Index Worker Attempt Settings Handoff v1

Status: `ACCEPTED HANDOFF CONTRACT / EXECUTION INTEGRATION IN PROGRESS / PRODUCTION ACTIVATION NOT AUTHORIZED`

Contract identity:
`resdb-index-worker-attempt-settings-v1`

## Purpose

This contract freezes the immutable settings snapshot transferred from one
Project Service scheduling decision to one Index Worker job. It is the bridge
between the project-local document-range user settings and the Provider's
validated v4 profile. It does not by itself authorize document-range execution.

The existing `resdb-index-worker-request-v1` remains unchanged. The next
versioned Worker request must carry exactly one handoff object; a running job
never re-reads mutable settings to alter an existing attempt.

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

## Next Slice

Introduce a versioned Worker request that requires this handoff, load or compose
the snapshot once in the Project Service before launch, and prove canonical
round-trip, missing/foreign/drifted settings failure, and running-attempt
pinning. That slice still does not require a representative large-source read.
