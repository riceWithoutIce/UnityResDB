# Incremental Reconcile and Delta Publication Contract

Status: Phase 3 slice 8B contract, version 1.

This contract freezes how the Unity Editor consumes a complete set of ordinary change-observation
batches after an Editor quiet window, resolves authoritative final facts through `AssetDatabase`,
publishes exactly one deterministic delta sequence, and acknowledges the selected queue. It does
not define bulk reconciliation, interrupted-commit recovery, SQLite delta application, or MCP
freshness composition; those remain Phase 3 slice 8C.

## Eligibility and selection

An ordinary incremental attempt is eligible only when all of the following are true:

- producer state has a non-null active graph, is dirty, has no staging generation, and its exact
  `pending_count` equals the fully validated pending batch count;
- every pending batch is canonical, project-local, non-bulk, produced by the current package and
  settings, and names the exact current active pointer as `base_active`; and
- the active snapshot plus every sequence from `1` through `active.produced_sequence` can be read
  and applied as one complete graph.

The consumer selects the entire pending directory, not a prefix. Any missing, corrupt, incompatible,
bulk, or count-mismatched evidence stops ordinary reconcile and requires 8C bulk recovery. Before
loading the graph, the producer CAS-transitions the selected dirty state to `reconciling` without
changing its active pointer or pending count.

## Editor scheduling and invalidation

The coordinator runs only in the main Editor process. It requires at least two idle updates and
500 ms of quiet time before starting or resuming work. Compilation, AssetDatabase updates, Play Mode
transitions, and manual pause reset that quiet window.

Each attempt captures both the observation revision and the global AssetDatabase build epoch. It
checks them around graph loading, every budgeted final-fact step, and immediately before publication.
An observation or epoch change discards the in-memory attempt and starts again after a new quiet
window. The selected queue, producer state, current tracked settings, and active graph must still be
byte-for-byte or value-equal at the publication gate.

## Final-fact merge

Observation batches are only an affected-path candidate set. The reconcile session reads final
GUID/path, main type, importer type, labels, and direct dependencies from `AssetDatabase`; callback
payloads never become resource truth.

The deterministic merge has these outcomes:

- repeated imports collapse to one final comparison;
- a move chain emits at most one `put_asset` with the base path as `previous_path` and the final path
  in the Asset record;
- create then delete with no base and no final asset is a no-op;
- an included base asset that disappears emits `deleted`;
- an included base asset that still exists outside coverage emits `out_of_scope`;
- a different final GUID at the same path emits `guid_replaced` for the old GUID and a new put for
  the replacement GUID; and
- each put contains the complete final outgoing direct dependency GUID set, not an edge patch.

When a GUID newly enters the covered graph, the session budget-scans every final in-scope source's
direct dependencies. This is required to recover incoming edges that were previously omitted because
their target was out of scope. Otherwise only affected surviving source GUIDs need dependency reads.

Operations are unique by affected GUID and ordinally sorted. Applying them to the selected base must
produce a graph with unique GUIDs and exact paths, no self or dangling edges, and strict canonical
ordering. A semantically unchanged batch set still publishes a zero-byte `operations.jsonl` and
advances the sequence by one; acknowledgement must never occur without an immutable delta receipt.

## Delta chain and active reads

For sequence `N`, the producer writes beneath
`Library/ResDB/export/deltas/<generation>/<N>/`:

1. canonical `operations.jsonl`, including the valid zero-byte form; then
2. canonical `manifest.json`, whose `from_sequence=N-1`, `to_sequence=N`, and
   `previous_manifest_sha256` bind it to the prior active head.

The snapshot manifest hash remains fixed for the generation. The producer active pointer advances
only `produced_sequence` and `head_manifest_sha256`.

A Unity-side active reader must validate the base snapshot and apply every delta manifest and payload
in sequence order. Identity, settings, coverage, sequence, previous-head hash, payload descriptor,
canonical operation encoding, operation preconditions, and final graph invariants all fail closed.
The returned query context uses the selected active sequence, not fixed sequence zero. No missing or
invalid sequence may fall back to the base snapshot or a shorter prefix.

## Commit order

After the final publication gate, one ordinary reconcile commits in this exact order:

1. write and validate immutable `operations.jsonl`;
2. write and validate immutable delta `manifest.json`;
3. CAS-advance producer active to the new head while keeping `phase=reconciling`, `dirty=true`, and
   the original pending count;
4. atomically rename the entire `watch/pending` directory to
   `watch/acknowledged/<generation>/<sequence>-<head-manifest-sha256>/` after exact-set validation;
5. CAS-write `phase=ready`, `dirty=false`, and `pending_count=0` while preserving the new active head.

The acknowledged directory is immutable evidence. Replaying acknowledgement is accepted only when
no new pending directory exists and the acknowledged contents still exactly match the selected set.

## Failure boundary

Every interrupted window remains conservative:

- delta directory without producer advancement: active remains old and dirty;
- producer advanced but pending still present: new active remains dirty and reconciling;
- pending renamed but clean state absent: acknowledged evidence exists while producer remains dirty;
- any CAS, queue, graph, or protocol failure: the coordinator fails closed and does not claim fresh.

Slice 8B deliberately does not delete orphan delta directories, infer which interrupted step should
resume, repair queue/state disagreement, or apply deltas to SQLite. Startup recovery of these states,
directory and Git/SVN bulk changes, consumer convergence, and safe compaction are 8C responsibilities.

## Required validation

The 8B suite covers canonical delta fixture parity, empty deltas, consecutive sequence manifests,
path exchange, full outgoing-edge replacement, GUID replacement, dangling/precondition rejection,
immutable publication faults, whole-directory acknowledgement, repeated imports, move chains,
delete reasons, create-delete no-op, newly visible incoming edges, two-sequence active reads, startup
chain validation, quiet/busy/manual scheduling, observation invalidation, and every producer/queue
commit fault window.
