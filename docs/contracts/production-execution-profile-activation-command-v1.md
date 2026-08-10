# Production Execution Profile Activation Command v1 Contract

Status: accepted Project Service command baseline on 2026-08-10.

This contract adds one project-local command channel for selecting an immutable,
package-registered production execution profile. It does not add a fourth
`resdb-editor-command-v1` meaning or change the three fixed index, run-control,
and cancellation slots.

## 1. Authority boundary

Only a visible Unity Window action may create an activation request. The Window
selects one exact registry tuple, observes the exact active tuple, writes one
bounded request, and returns. It must not write, replace, delete, or repair the
active binding directly.

Only the owning Project Service validates, claims, applies, and acknowledges an
activation request. MCP, status polling, Editor open, automatic maintenance,
package import, and a read-only query cannot create or apply one. The Project
Control Window implements the sole producer. CLI, HTTP, arbitrary project code,
and MCP do not expose activation producers.

An activation command changes only generated execution-profile selection. It
does not authorize a source read, start an Index Worker, start a full build, or
change any profile document or user setting.

## 2. Fixed project-local channel

The channel uses one fixed file at each transition:

```text
<unity-project>/Library/ResDB/control/external-v1/
  requests/execution-profile-activation.request.json
  claims/execution-profile-activation.claim.json
  acks/execution-profile-activation.ack.json
```

The active binding remains separately owned by the Project Service:

```text
<unity-project>/Library/ResDB/service/external-v1/execution-profile/active.json
```

Every channel document is strict canonical JSON, ends with exactly one LF, is
no larger than 64 KiB, and is confined by the existing project-local ownership
and reparse-point checks. Request claim is a same-volume file move. Ack
publication is a write-through temporary file followed by atomic create or
replace. The claim is deleted only after its ack is durable.

At most one request, one claim, and one ack exist regardless of click count,
asset count, profile count, or service lifetime. A pending request is
create-new; it cannot be overwritten by a later selection.

## 3. Request

The request schema is
`resdb-production-execution-profile-activation-request-v1`. Its canonical field
order is:

```text
schema
authority
command_id
config_hash
created_utc
expected_active
instance_id
package_version
project_id
target
```

`authority` is exactly `unity_window`. Project ID, path-derived instance ID,
whole-configuration hash, Package version, UUID-v4 command ID, and whole-second
UTC time bind the request to one initialized checkout.

The Setup tab presents the active profile, activation epoch, queued or applying
target, and latest acknowledgement without expanding advanced controls. The
default-collapsed `Advanced` section contains a package-registry popup and the
selected profile's input, source, Working Set, candidate-database, target-time,
and hard-elapsed limits. It does not expose raw Worker or Parser counts.

Request submission is disabled when configuration, service status, another
control slot, or profile state is invalid, the Service is `running` or
`draining`, a request or claim already exists, or the selected tuple already
matches the active tuple. Before a different tuple is submitted, the Window
displays the current and requested capacity summaries for explicit confirmation.
One confirmed action performs only the create-new request write; it does not wait
for application or mutate `active.json`.

`expected_active` contains:

```text
profile_id
profile_version
configuration_sha256
activation_epoch
```

`target` contains the same tuple without an epoch. Both tuples must resolve to
the immutable package registry and reproduce the registered configuration hash
before the request moves out of its request slot. Unknown, hash-mismatched,
malformed, noncanonical, oversized, foreign, or incompatible input stays
byte-for-byte in that slot, receives no ack, and makes service status fail
closed.

The machine-readable request contract is
[production-execution-profile-activation-request-v1.schema.json](production-execution-profile-activation-request-v1.schema.json).

## 4. Ordering and admission

One adapter pass processes control in this order:

```text
Editor session observation
cancel
pause or resume
profile activation
index admission
status publication
```

This order lets an earlier cancellation or run-control request establish the
lifecycle snapshot against which activation is judged, and prevents an index
request from starting between the activation gate and active-binding
publication.

A valid pending activation may start an initialized `stopped` service with
`UnityWindow` origin only when no Editor-closing observation is active. It may
move only to `idle`; activation itself never starts a Worker. The existing
profile store then requires `idle`, zero active Workers, exclusive launch and
Worker locks, and empty owned Worker staging while it publishes a changed
binding.

The Editor Supervisor treats a valid project-bound activation request or claim
as an explicit reason to launch the project-local Service even before the first
complete active generation exists. It validates both fixed files before launch.
A malformed, noncanonical, unknown, hash-mismatched, or foreign request or claim
fails closed in the Editor and does not launch a Service. An acknowledgement by
itself is not a launch reason.

If the service is `running` or `draining`, the valid request is claimed and
receives a terminal `rejected` ack with
`production_profile_activation_not_idle`. The current Worker and active profile
remain unchanged. Paused idle state remains idle and may activate because it
has no Worker or staging ownership.

## 5. Compare-and-swap semantics

The request is a compare-and-swap operation over the complete active identity.
Immediately before activation, the Service observes the authoritative active
binding and compares ID, version, configuration hash, and epoch to
`expected_active`. The profile store repeats that complete comparison after it
holds both Worker locks and before it can publish the target binding.

- Exact expected identity plus a different registered target publishes the
  target at `activation_epoch + 1` and returns `activated`.
- Exact expected identity plus the already active target returns `unchanged`.
  It does not rewrite `active.json` or increment its epoch.
- A different current identity returns `rejected` with
  `production_profile_activation_state_changed`.
- Lock, lifecycle, staging, overflow, I/O, or publication rejection returns a
  bounded stable error and must leave the observed active tuple unchanged.

No branch clamps a limit, chooses a nearby profile, silently retries against a
new epoch, falls back to bootstrap, repairs state, cleans staging, or starts an
ordinary Parser route.

## 6. Acknowledgement and recovery

The ack schema is
`resdb-production-execution-profile-activation-ack-v1`. Its canonical field
order is:

```text
schema
active
command_id
completed_utc
config_hash
disposition
error_code
error_message
instance_id
package_version
project_id
target
```

`disposition` is one of `activated`, `unchanged`, or `rejected`. Successful
acks have empty error fields and require `active` to equal `target` plus the
resulting epoch. Rejected acks carry nonempty bounded error code and message,
the preserved active identity, and the originally requested target. Every ack
is bound to the same command, project, instance, configuration, Package, and
registered target as its claim.

The machine-readable ack contract is
[production-execution-profile-activation-ack-v1.schema.json](production-execution-profile-activation-ack-v1.schema.json).

Recovery has two explicit boundaries:

- If a matching ack is durable but its claim remains, the next pass deletes the
  claim without applying the command again.
- If a changed binding is durable but the ack was not written, recovery accepts
  only the exact requested target at exactly `expected epoch + 1`. It publishes
  `activated`, keeps that epoch, and does not call activation again.

An unchanged operation is naturally replayable: the current identity still
equals `expected_active`, and the profile store returns `unchanged` without a
write. Any other claim/current combination follows ordinary CAS rejection; it
is not classified as successful crash recovery.

If a rejected activation unexpectedly changes the active tuple, the processor
fails closed with `production_profile_activation_rollback_drift`, retains the
claim, and does not publish a misleading ack.

## 7. Required validation

- canonical valid requests remain project/configuration bound before claim;
- idle activation publishes the exact target at epoch one and an `activated`
  ack;
- same-target activation returns `unchanged` without file or epoch mutation;
- stale expected-active identity receives a terminal rejected ack;
- a running Worker receives a terminal rejected ack and remains running;
- restart after binding publication completes the ack without producing epoch
  two;
- invalid target identity or hash stays unchanged in the request slot;
- the Window request is byte-compatible with the Service schema and binds the
  exact observed active identity plus current project configuration;
- missing active state selects bootstrap epoch zero without creating a
  directory, and enqueue never writes the active binding;
- request and claim slots prevent a later Window action from overwriting work;
- activated, unchanged, and rejected acknowledgements remain bounded read-only
  Window state;
- a valid activation request or claim satisfies the Supervisor start predicate,
  while invalid activation state fails closed before launch;
- request, claim, ack, active binding, and status writes remain project-local;
  and
- the complete generated Project Service suite runs without Unity,
  AssetDatabase, or representative source reads.

## 8. Out of scope

- CLI, MCP, HTTP, or arbitrary project-authored activation producers;
- editing package registry tuples or raw Worker limits;
- representative-project authorization, source scanning, or full builds;
- automatic profile selection or hardware-based tuning; and
- declaring a development profile production-ready.
