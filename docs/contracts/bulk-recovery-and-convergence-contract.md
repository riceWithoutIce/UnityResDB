# Bulk Recovery and SQLite Convergence Contract

Status: Phase 3 slice 8C contract, version 1.

This contract defines how UnityResDB closes the conservative states left by ordinary incremental
publication, recovers directory and Git/SVN-scale changes, and advances the project-local SQLite
consumer to the producer's complete active chain. It does not add MCP transport, an online lease,
or generation retention policy.

## Recovery authority

Recovery may use only tracked settings, the project-local producer pointer, immutable snapshot and
delta manifests, and queue evidence beneath the same checkout's `Library/ResDB`. It never parses
Unity YAML, `.meta`, code, or business files and never searches another project or user directory.

Every transition is fail-closed and idempotent:

- an unreferenced next-sequence directory may be reused only when its manifest extends the current
  active head and its canonical operations exactly match a newly reconciled delta;
- an incomplete, invalid, or conflicting unreferenced next-sequence directory is moved intact to
  project-local recovery evidence before the sequence path is reused;
- when producer active already names delta `N`, pending batches whose `base_active` equals delta
  `N`'s reconstructed previous active belong to that interrupted commit; they are moved to the
  head-bound acknowledgement while batches based on the current active remain pending;
- an existing acknowledgement is revalidated before dirty state is cleared; and
- ambiguous ownership, a chain gap or fork, unsafe path, unknown queue evidence, or a state/count
  contradiction never clears `dirty` and never reports `fresh`.

No active snapshot, active delta, acknowledged evidence, or consumer revision is deleted by this
slice. Recovery evidence is retained for later measured compaction.

## Bulk reconciliation

Directory observations, sticky bulk markers, invalid or missing queue evidence, base/settings
mismatch, and callback overflow enter bulk reconciliation after the normal Editor quiet window.
The previous complete active graph remains queryable throughout the operation.

The 8C correctness baseline uses the existing budgeted, checkpointed snapshot kernel to enumerate
the complete declared coverage and read authoritative final metadata and direct dependencies from
`AssetDatabase`. Compilation, import/update activity, Play Mode transitions, tracked settings
changes, or a changed AssetDatabase epoch invalidate the attempt and require another quiet window.

A successful bulk build publishes a new UUID generation at sequence zero. Its commit order is:

1. validate and commit the immutable snapshot payloads and manifest;
2. atomically archive the entire safe pending directory, including bulk or otherwise invalid
   ordinary batches, beneath a generation/head-bound bulk acknowledgement; and
3. after revalidating that acknowledgement, CAS-switch producer active to the new snapshot and in
   the same state replacement write `phase=ready`, `dirty=false`, and `pending_count=0`.

The acknowledgement receipt binds a canonical, filename-ordered inventory of every archived
regular file by name, byte count, and SHA-256. Receipt replay recomputes that inventory and rejects
missing, added, modified, nested, or reparse-point evidence before producer state can become clean.
All atomic write and move endpoints use one normalized Windows path form; when either endpoint
requires an extended-length path, both endpoints use the same `\\?\` form so a deep checkout cannot
turn an otherwise same-volume rename into a cross-root failure.

The producer pointer remains on the old complete graph until the final CAS. If no pending directory
survives but dirty recovery evidence exists, the same full snapshot proof may clear it only through
the explicit bulk acknowledgement. A crash at any step resumes from the checkpoint, immutable
snapshot, or acknowledgement without exposing a partial graph.

This full authoritative rebuild is intentionally the 8C baseline. A later optimization may keep
checkout-local dependency fingerprints and avoid rereading unchanged assets, but it must preserve
the same final graph and failure semantics and will be accepted only with Phase 5 measurements.

## Producer/consumer chain selection

The sidecar reads producer state A, validates the snapshot plus every delta through
`active.produced_sequence`, and rereads producer state B. A and B must be byte-identical before the
consumer pointer can advance. The sidecar never consumes an unreferenced delta prefix or scans for a
newer generation than the producer pointer names.

Each immutable SQLite revision is addressed by generation, applied sequence, and applied head hash:

```text
Library/ResDB/index/generations/
  <generation>/
    <sequence>-<applied-head-manifest-sha256>/
      resdb.sqlite
```

Sequence zero may be rebuilt from the snapshot. When a validated consumer revision is an ancestor
of the producer head in the same generation, the sidecar copies that immutable database into
project-local staging and applies only the missing consecutive deltas. A generation mismatch,
non-ancestor consumer, legacy index schema, or absent complete consumer rebuilds from sequence zero
and then applies the complete delta chain.

## SQLite delta transaction

All missing operations are applied to one staging database under the checkout-local writer lock.
For each sequence the sidecar validates identity, coverage, previous-head hash, payload descriptor,
canonical ordering, unique affected GUIDs, and operation preconditions before mutation.

One SQLite transaction:

- validates every affected GUID and `previous_path` against the current materialized graph;
- removes outgoing edges for every put/delete and incoming edges only for deleted GUIDs;
- stages existing put paths so path exchanges cannot violate uniqueness mid-transaction;
- replaces complete Asset metadata and labels for puts;
- inserts each put's complete final outgoing direct edge set after all final assets exist;
- rejects dangling/self edges and any path/GUID collision; and
- advances materialized counts/hashes, `applied_sequence`, and applied head hash.

After commit the database must pass schema, integrity, foreign-key, identity, coverage, metadata,
canonical Asset/Edge content, and full producer-graph parity checks. It is flushed with no WAL,
SHM, or journal files, then its staging directory is atomically renamed to the immutable revision
path. Only after a second stable producer-state check does `consumer-state.json` atomically point to
that revision. A failure keeps the old consumer active queryable.

## Required validation

The 8C suite covers:

- complete, partial, conflicting, and reusable orphan delta publication;
- active-advanced, partially acknowledged, acknowledged-but-dirty, and new-batch-during-recovery
  restart states;
- directory/bulk markers, invalid queue evidence, snapshot checkpoint restart, and all four bulk
  commit windows;
- zero-operation, put, delete, move/path exchange, GUID replacement, labels, outgoing-edge
  replacement, multi-sequence, generation replacement, and legacy SQLite rebuild;
- SQLite apply/rename/pointer fault injection with the previous consumer remaining readable;
- producer A/B instability, chain gaps/forks, database tampering, project/checkout mismatch, and
  missing or unsafe artifacts all failing closed; and
- final Unity graph, SQLite graph, producer head, and consumer head converging exactly.
