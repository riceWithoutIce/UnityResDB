# Active Published Snapshot Reader Contract

Status: Phase 2 slice 6B contract extended by Phase 3 slice 8B, version 2.

This contract freezes how a read-only consumer selects and validates one
active snapshot and its complete ordered delta chain beneath the current Unity
checkout's `Library/ResDB`. It does not define SQLite application, online
freshness composition, or an MCP response format.

## Selection boundary

The reader receives the selected project's validated settings only to bind the
read to its `project_id`, checkout-derived `instance_id`, and project-local
`Library/ResDB` root. It reads canonical `state/producer-state.json` and follows
exactly its non-null `active` pointer.

The reader never scans generation directories, chooses a staging generation,
falls back to an orphan, or reads another checkout. A missing state file or a
null active pointer is an explicit unavailable outcome. A referenced artifact
that is missing or invalid is corruption and fails closed rather than becoming
unavailable or triggering fallback.

Sequence zero selects only the base snapshot. A positive produced sequence
requires every delta from `1` through `active.produced_sequence` to exist,
validate, and apply in order. Returning the base snapshot or a shorter valid
prefix would misrepresent the active graph and is forbidden.

Producer `phase`, `dirty`, `pending_count`, `staging_generation`, and
`last_error` do not affect whether the immutable selected active graph can be
read. In particular, an old active graph remains readable while a new settings
hash or generation is building or has failed.

## Manifest identity

The exact `manifest.json` bytes must be canonical and hash to
`active.snapshot_manifest_sha256`. Its project and instance must match both the
selected checkout and producer state. Its generation and settings hash must
match the active pointer. Its coverage must reproduce its own settings hash.

The active manifest's settings hash and coverage are authoritative for the
returned snapshot. They are not replaced with, or required to equal, the
currently tracked settings. This preserves the identity of an older complete
generation during replacement work.

Each delta manifest must match the snapshot's project, checkout, generation,
settings, producer version, and exact coverage. Its from/to sequence and
previous-manifest hash must extend the prior selected head by exactly one. The
hash of the final delta manifest must equal `active.head_manifest_sha256`.

## Payload validation

Only the fixed `assets.jsonl`, `edges.jsonl`, and per-sequence
`operations.jsonl` files named by their manifests are read. For each payload,
the reader holds one immutable read handle and first validates exact byte count,
LF-derived record count, and SHA-256. It then seeks that same handle to the start
and parses each record as canonical UTF-8 JSONL.

The reader rejects BOM, CRLF, blank records, missing final LF, non-canonical
member order or encoding, duplicate JSON members, unknown/missing members, and
any descriptor mismatch. Empty payloads are exactly zero bytes.

## Asset and graph validation

Every Asset must have:

- an exact lowercase Unity GUID;
- canonical path, normalized path, and extension relationships;
- canonical type identifiers and strictly ordered, non-empty unique labels;
- the fixed `asset` / `present` constants; and
- inclusion under the manifest's effective coverage policy.

Assets are strictly GUID ordered with unique GUIDs and exact paths.

Every DependencyEdge must have the fixed record and relation constants, valid
GUID endpoints present in the same Asset set, and distinct source and target.
Edges are strictly ordered by source GUID, target GUID, and relation kind, which
also excludes duplicates.

Each delta operation is canonical, unique by affected GUID, and strictly GUID
ordered. A put or delete must match the immediately preceding graph's base
precondition. A put replaces the complete outgoing edge set for its GUID; a
delete removes the asset and all incident edges. Every intermediate and final
graph must satisfy the same Asset and DependencyEdge invariants. An empty delta
is exactly a zero-byte operations payload and still advances the selected
sequence.

## Returned session

A successful read returns an immutable published snapshot containing:

- the validated producer state selection;
- the parsed manifest and SHA-256 of its exact bytes;
- the complete Asset and DependencyEdge collections; and
- a query context derived only from manifest project, instance, settings,
  coverage, generation, and the selected active sequence.

The in-memory read index may consume this object without consulting
AssetDatabase, current settings coverage, another generation, or the
filesystem again.

## Concurrency and deferred work

The producer state pointer is selected atomically. If the producer later
switches active generations, the already selected immutable generation remains
an internally valid query snapshot. Producer-state A/B observation, retries,
availability, freshness classification, `require_fresh`, opaque cursors, and
public response envelopes belong to slice 6C.

SQLite delta application, sidecar packaging, MCP, network access, fallback
scans, and mutation or repair of producer artifacts remain outside this reader.
