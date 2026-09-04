# Project Service Control Adapter v1 Contract

Status: accepted Integration C-2 adapter baseline on 2026-07-27.

This contract connects the Integration C-1 Unity Window files to the reviewed
Project Service lifecycle without yet installing or hosting a production
service. It defines one project-local service adapter, recoverable fixed command
slots, Editor session observation, and bounded status publication.

## Capability boundary

The Unity Window remains the visible authority for initialization and manual
index control. Its button handlers enqueue one fixed request and return. Unity
does not scan resources, start an Index Worker, wait for service progress, or
call MCP while handling a command.

The Project Service adapter may:

- read the initialized project configuration and Editor session;
- atomically claim one fixed Unity Window request;
- apply the request to the lifecycle coordinator;
- acknowledge a terminal or immediately applied command; and
- atomically replace one bounded status document.

It does not grant MCP write authority. MCP cannot create configuration,
requests, claims, acknowledgements, status, a service, or an Index Worker.

## Project-local files

The baseline control files remain below:

```text
Library/ResDB/control/external-v1/
  project.json
  editor-session.json
  requests/
    index.request.json
    run-control.request.json
    cancel.request.json
  claims/
    index.claim.json
    run-control.claim.json
    cancel.claim.json
  acks/
    index.ack.json
    run-control.ack.json
    cancel.ack.json
  status/
    project-service.json
```

Each input and output is strict canonical JSON, ends in one LF, and is capped at
64 KiB. Project ID, path-derived instance ID, configuration hash, Package
version, schema, UUID, timestamp, and safe-integer fields fail closed before a
request moves. Reparse-point and path-escape checks run before directory or file
creation.

No operation modifies `Assets`, resource `.meta` files, `Packages`,
`ProjectSettings`, `.git`, `.svn`, hooks, or user-level Codex configuration.

The three command slots above remain frozen. Production execution-profile
selection uses a separate fixed request/claim/ack channel defined by the
[Production Execution Profile Activation Command v1 contract](production-execution-profile-activation-command-v1.md);
it does not add a command meaning to these slots.

## Editor session

After explicit project initialization, an `[InitializeOnLoad]` publisher writes
one `resdb-editor-session-v1` record for the open Editor process. It contains:

```text
project_id / instance_id / config_hash / package_version
session_id / sequence / state / updated_utc
editor_process_id / editor_process_start_unix_ms
```

Unix milliseconds remain inside the protocol safe-integer range; raw .NET
`DateTime.Ticks` do not. A graceful Editor quit atomically replaces `open` with
`closing`. Missing initialization causes no directory creation, no file write,
and no warning.

The adapter accepts `open` only when PID and process start time identify the
same live local process. A `closing` record, missing process, reused PID, or
start-time mismatch is an Editor-close observation. Sequence regression within
one session fails closed. A new Editor process or Domain Reload may use a new
session ID and restart its sequence.

## Claim and acknowledgement

The service validates a request in its original fixed slot before moving it.
Claim is a same-volume atomic rename from `requests` to `claims`; no copied or
partially parsed request is executable. An existing unacknowledged claim is
recovered as the same command rather than duplicated.

`resdb-editor-command-ack-v1` is atomically replaced in the matching fixed ack
slot. The claim is deleted only after the ack is durable. If the service crashes
after ack publication but before claim deletion, the next adapter observes the
matching command ID, retires the completed claim, and does not execute it again.
An ack for another command or slot cannot retire a claim.

A newer Window request may coexist with one active claim because both locations
are fixed. Per command class, retained request, claim, and ack state therefore
remains constant-sized and independent of asset or event count.

Each admitted Index job also owns one bounded `resdb-project-service-index-lifecycle-v1`
receipt at `Library/ResDB/service/external-v1/runtime/worker/control/<job-id>.lifecycle.json`
(or the isomorphic synthetic run root). The receipt is strict canonical JSON with one
trailing LF, a 64 KiB cap, project-local containment, reparse checks, atomic durable
replacement, and the same bounded sharing/lock retry policy as other control files.
It records immutable project/configuration identity, request and claim hashes,
service and Worker process identities, launch/concurrency evidence, terminal result
schema/hash, generation where published, acknowledgement hash for external commands,
and whether claim retirement is eligible. Internal reconcile and tail jobs use the
same schema with `origin=internal` and canonical empty external command fields.

The durable stages are monotonic: `request_validated`, `claimed`,
`worker_launched`, then `terminal`. An internal job begins at `claimed` because it
has no external request or claim. A stage or identity conflict fails closed and keeps
the existing receipt and claim. Terminal convergence publishes the command ack and
service status, then the terminal receipt, and only then retires the matching claim.
Restart reuses a persisted terminal result and receipt; it never launches a second
Worker. A receipt write failure therefore leaves the claim available for recovery.
A published Worker terminal record is strictly `resdb-index-worker-result-v3`.
Failure or cancellation before Worker launch instead hashes the bounded
`resdb-project-service-index-terminal-v1` service terminal record; it does not
fabricate a Worker result.

Malformed, noncanonical, wrong-slot, foreign-project, or incompatible requests
remain byte-for-byte in their original location. The adapter publishes a failed
status but does not repair, replace, quarantine, or acknowledge them.

## Command semantics

| Command | Admission and acknowledgement |
| --- | --- |
| `full_index` | Starts first full only with Unity Window authority; after a complete active index it is manual full. The claim remains until Worker terminal state. |
| `incremental_index` | Requires a complete active index and Unity Window authority. A paused service leaves it unclaimed. |
| `pause` / `resume` | Applies immediately to the one coordinator and receives `completed`. Pause prevents new jobs; it does not create a worker. |
| `cancel` | Signals the one active job, or retires one pending/recovered Index claim as `cancelled`, then receives `completed`. |

An explicit valid Window command may start a stopped initialized service when no
Editor-close observation is active. Editor-open automatic start remains denied
until one complete active generation exists. A cancelled or failed first full
does not open that gate.

Index claims remain present while work is active. Only `published`, `failed`, or
`cancelled` Worker terminal state completes them. Completion arguments and ack
semantics validate before lifecycle state changes. A published result must name
one UUID-v4 generation; failed work requires a bounded error code and message;
cancelled work cannot publish a generation.

A restart treats a canonical Index claim as pending control-plane work. Before
starting any Worker, the host derives the claim's deterministic job ID and, when
the terminal result already exists, strictly reopens the persisted request,
Manifest receipt, result, current configuration identity, and active generation.
Any mismatch fails closed without replacing the result, acknowledgement, or
claim. A valid recovered result maps uniformly to `published`, `failed`, or
`cancelled`; cancelled acknowledgements contain no error fields.

Terminal convergence is ordered: first publish the canonical acknowledgement,
then publish terminal service status, then delete the still-matching claim.
Consequently a process exit after either durable publication is idempotently
recoverable. An existing same-command acknowledgement is accepted only when its
terminal disposition and error fields match the recovered result. An older or
different acknowledgement is atomically replaced and never causes the claim to
be discarded before status convergence.

## Close and drain

- Editor close while idle changes the coordinator to `stopped` immediately.
- Editor close while one job runs changes it to `draining`.
- Draining rejects new Index work while retaining exactly one active claim.
- The active bounded job may publish or roll back, acknowledges its claim, and
  then changes the service to `stopped`.
- A dead or PID-reused Editor follows the same path as graceful close.

This adapter exposes the lifecycle decision but does not yet own a production
process exit loop. The later host must release its service lease and exit after
the coordinator reaches `stopped`.

## Status

Every adapter pass may atomically replace the existing
`resdb-project-service-status-v1` document. It includes service and Worker state,
active generation, first-full gate, pause/dirty state, progress, Asset/edge
counts, elapsed and CPU milliseconds, Working Set, database bytes, last error,
and update time.

Acknowledgement and status replacement retain durable temporary writes,
`Flush(true)`, same-volume atomic replace, and path containment. Windows sharing
violation 32 and lock violation 33 receive a bounded 41-attempt retry with a
5 ms delay; budget exhaustion and every other I/O error fail closed. Writes for
one operation remain serialized by the service loop.

Status is observational. Reading it from the Unity Window cannot start, repair,
refresh, reconcile, migrate, compact, or wait for work. Invalid or oversized
status remains read-only and fails closed.

## Required validation

- Unity canonical configuration and Editor session bytes are accepted exactly;
- session process time fits the safe-integer contract;
- three fixed request/claim/ack slots remain bounded;
- claim is atomic and an existing claim is recovered without duplication;
- ack-before-claim-delete crash recovery prevents repeat execution;
- terminal request/result recovery validates claim, job, generation,
  configuration, Manifest, and active-generation identity without starting a
  second Worker;
- published, failed, and cancelled recovery converges acknowledgement, status,
  and claim deletion idempotently;
- sharing/lock replacement retry succeeds within budget and fails closed on
  exhaustion or unrelated I/O;
- wrong-slot and foreign requests remain unchanged and unclaimed;
- Editor open cannot start the first full index;
- visible first full enables later automatic Editor-open start;
- pause, resume, cancel, and manual incremental semantics preserve one worker;
- invalid completion cannot mutate coordinator or claim state;
- graceful and dead-Editor idle close stop immediately;
- busy close drains one job and then stops;
- status is canonical, project-bound, and no larger than 64 KiB; and
- every generated write remains under project `Library/ResDB`.

The isolated validation uses synthetic projects and does not start Unity,
AssetDatabase, MCP, or a production Project Service host. A separate ordinary
Unity EditMode gate is required; run-specific counts and timing stay in the
generated acceptance report.

## Out of scope

- production Project Service installation, launch, lease loop, and exit host;
- dispatch from an Index claim into the real Manifest/Worker pipeline;
- automatic Watcher/Reconcile activation and durable dirty scheduling;
- project-level Codex MCP configuration and stdio bridge;
- the shared read-only Query Manager and five MCP tools;
- editable Roots, Excludes, Providers, and accepted numeric limits; and
- repository-fixture or representative-project indexing acceptance.
