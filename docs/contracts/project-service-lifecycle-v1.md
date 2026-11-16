# Project Service Lifecycle v1 Contract

Status: accepted Integration B lifecycle baseline on 2026-07-27.

This contract freezes the one-checkout Project Service and Index Worker
ownership boundary before Watcher aggregation, Manifest Reconcile, IPC, or
production activation is implemented. It refines the lifecycle decisions in
`external-source-reference-index-v1.md` without changing source or query
semantics.

## Bootstrap authority

- `Initialize Project` is accepted only from the visible Unity Window control
  surface.
- The first full index is accepted only from a visible Unity Window command.
- Editor open, service launch, initialization, MCP connection, and MCP query do
  not start the first full index.
- Editor-open automatic service start is allowed only after project
  initialization and one complete active index.
- A failed or cancelled first full index does not enable automatic maintenance.

## Service ownership

Owner snapshot publication and correctness-critical reads cooperate through
`UnityResDBOwnerSnapshot` (TASK275). This Windows session-local named kernel mutex
is separate from the exclusive `service.lock` lease. Its name is
`Local\UnityResDB.OwnerSnapshot.v1.` plus SHA256 of the normalized absolute owner
path, folded by Windows `CharUpperBuffW`, encoded as UTF-16LE. Ordinary and extended
drive/UNC spellings, separators and case share the same name. The shared Python
candidate uses the same algorithm. Reparse inputs and foreign caller scopes remain
rejected; this coordination is not protection against a noncooperating writer.

Acquisition waits at most a 250 ms kernel wait request. Timeout or abandoned
ownership fails closed; an abandoned acquisition is released before returning the
error. Validation/existence checks and the complete snapshot open/copy run while
held. First publication, heartbeat `File.Replace`, and stopped publication also
run while held. Existing open snapshots remain immutable. Readers do not retry
file reads, excuse absence or change the 1 s / 5 s observation clocks. All mutex
ownership and handles close lexically, preserving primary and cleanup diagnostics.

This requires matching participating writer and readers in one Windows session.
Creating a mutex does not establish that an installed older runtime participates.
TASK275 verifies local source only; installed runtime and historical evidence stay
unchanged. The selected candidate preflight explicitly refuses operation until a
matching runtime distribution is separately bound and verified. Owner JSON schema,
identity, heartbeat and freshness semantics are unchanged.

One checkout owns at most one Project Service lease. The operating-system file
lease is authoritative while held. The persisted owner descriptor contains:

```text
project_id
instance_id
process_id
process_start_utc_ticks
launch_id
heartbeat_utc
heartbeat_sequence
lease_state
```

PID alone never proves ownership. A second service fails closed while the file
lease is held, regardless of heartbeat age. An active descriptor may be
recovered as stale only after the file lease is absent. A descriptor belonging
to another project or instance, an invalid descriptor, or owner drift during a
heartbeat fails closed and is not overwritten.

A clean stop records `lease_state=stopped` before releasing the lease. A crash
may leave `lease_state=active`; the next owner retains the previous descriptor
as recovery evidence when it acquires the otherwise-free lease.

Editor observation first validates the complete descriptor and matching project/
instance. A valid stopped owner is historical and needs no process inspection.
An active owner whose process is missing/exited or whose start time provably
differs is absent; inaccessible/unknown identity or a wrong executable remains
uncertain. Observation is read-only and absence never proves lease availability.
Stopped/stale bytes remain prior-owner evidence until a compatible successor
actually acquires the exclusive lease; lock-file existence alone is not a lock.

## Lifecycle states

```text
stopped -> idle -> running -> idle
                    |
Editor closes       v
                 draining -> stopped
```

- `stopped`: no service execution ownership is active.
- `idle`: service lease is active and no Index Worker is running.
- `running`: exactly one Index Worker job is active.
- `draining`: Editor close occurred during a job. New jobs are rejected; the
  current bounded job completes or fails, records later dirtiness, and exits.

Editor close stops an idle service immediately. A tail marker means work is
still pending; stopping preserves it as dirty state rather than reporting
fresh. Every real worker will retain separate cancellation, resource, and
liveness limits in a later integration slice.

## Index job admission

| Job | Required authority | Required state |
| --- | --- | --- |
| First full | Unity Window | initialized, no complete active index, idle |
| Manual full | Unity Window | complete active index, idle |
| Automatic incremental | automatic maintenance policy | complete active index, idle |
| Tail reconcile | internal service dispatch | complete active index, idle, tail pending |

MCP has no index-control authority. It cannot start the service, submit a job,
create a worker, wait for a worker, or obtain a writer lease. A read-only query
may observe only persisted service/index state and a validated active revision.

## Single worker and bounded tail

- `active_workers` is always zero or one.
- A file, event, resource, directory, batch member, MCP request, or client
  session never creates another worker.
- Automatic changes arriving during any active job, including the first full
  index, collapse into one boolean-sized tail marker plus bounded counters.
- Event count does not increase the number of tail jobs or retained path
  objects in this lifecycle layer.
- After a successful first full index, its pending tail may become one follow-up
  job. If the first full fails, the tail remains dirty and cannot enable
  automatic maintenance.
- Changes arriving during draining update the one tail marker and dirty state;
  they do not prevent service exit.

The later Watcher aggregation slice may attach one bounded payload to this tail
marker, but cannot change its one-job ownership rule.

## Filesystem boundary

Service owner state, POC state, runtime state, logs, and reports are written only
beneath the selected checkout's `Library/ResDB`. Absolute paths outside that
root and reparse-point crossings fail before directory or file creation.

The service never modifies `Assets`, `.meta`, Package manifests/locks/sources,
`ProjectSettings`, `.git`, `.svn`, hooks, or user-global configuration. This
contract does not grant the future Index Worker broader write authority.

## Required validation

- explicit initialization and first-full authority;
- Editor open denied before, and accepted after, a complete active index;
- MCP query and index-request attempts creating no service or worker;
- 10,000 changes during one job producing one tail and one active worker;
- idle exit and busy draining with later dirtiness preserved;
- exclusive lease contention, monotonic heartbeat, and clean restart;
- stale active descriptor recovery using process start identity, not PID alone;
- project/instance mismatch and malformed owner descriptors failing closed; and
- all generated writes remaining under project `Library/ResDB`.

## Out of scope

- FileSystemWatcher creation, callback behavior, path normalization, and event
  pressure policy;
- quiet-window aggregation and source/`.meta` pairing;
- targeted, subtree, or full Manifest Reconcile;
- actual Index Worker process launch and Fact Aggregator integration;
- project-local IPC, query dispatch, MCP transport, and Unity Window UI; and
- production automatic maintenance or numeric acceptance budgets.
