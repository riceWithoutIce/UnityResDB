# Snapshot, Delta, Generation, and Index State Protocol

Status: evolved contract; protocol schema versions 1 and 2 are readable, and package 0.2.0 produces version 2 only.

This contract freezes the cross-process resource graph, immutable export, hash-chain, and freshness semantics used by UnityResDB. It does not implement the Unity producer, a database, a sidecar, or MCP.

## Scope and ownership

Unity Editor is the only producer of Unity resource facts. It uses `AssetDatabase` and `AssetImporter`; consumers must never reconstruct missing facts by parsing YAML, `.meta`, code, or business files.

All generated data is checkout-local and resolves beneath `<unity_project_root>/Library/ResDB`:

```text
Library/ResDB/
  state/producer-state.json
  export/snapshots/<generation>/
    manifest.json
    assets.jsonl
    edges.jsonl
  export/deltas/<generation>/<to-sequence>/
    manifest.json
    operations.jsonl
  index/consumer-state.json
  index/generations/<generation>/...
```

Unity exclusively writes producer state and exports. A future sidecar exclusively writes consumer state and index data. `IndexState` is their read-only combined status. No artifact in this protocol may resolve through a user-global directory, another checkout, or a network service.

## Byte-level format

- JSON object member order and encoding use the JSON Canonicalization Scheme (JCS, RFC 8785).
- Strings are normalized to Unicode NFC before JCS serialization.
- Files use UTF-8 without a byte-order mark.
- A manifest or state file is one JCS object followed by one LF byte.
- A JSONL record is one JCS object followed by one LF byte. Blank lines are invalid.
- A non-empty JSONL payload has a final LF. An empty payload is exactly zero bytes.
- Duplicate JSON object keys are invalid even if a parser would otherwise keep one value.
- SHA-256 values are computed over the exact stored bytes and encoded as 64 lowercase hexadecimal characters.
- `created_utc` is RFC 3339 UTC at whole-second precision in the exact form `YYYY-MM-DDTHH:MM:SSZ`.

Every payload descriptor contains its basename, record count, byte count, and SHA-256. A consumer validates all four before parsing or applying the payload. File names are fixed by the schema and never contain paths.

## Identity and compatibility

Every manifest carries `protocol_schema_version`, `producer_version`, `project_id`, `instance_id`, `settings_hash`, and the complete effective coverage. At publication, the values must agree with the explicitly selected Unity project and its tracked `ProjectSettings/UnityResDBSettings.json`.

`coverage` repeats every settings field that affects inclusion and also freezes graph semantics. Protocol v1 uses:

- `asset_identity = main_asset_guid`
- `dependency_extraction = asset_database_get_dependencies_recursive_false`
- `dependency_scope = direct`
- `dependency_targets = in_scope_targets_only`
- `sub_assets = excluded`
- `dynamic_references = excluded`

Protocol v2 uses settings schema 2 and policy `unity_non_code_refs_v1`. It adds
`reference_target_main_types`, `asset_name = path_derived`,
`asset_labels = excluded`,
`dependency_targets = in_scope_resources_plus_reference_targets`,
`reference_target_metadata = identity_only`, and
`reference_target_outgoing_dependencies = excluded`. A v1 manifest remains
readable but cannot be used as the target of a new production build.

The coverage arrays are duplicate-free and ordinally sorted in manifests. Their settings subset must reproduce that manifest's `settings_hash` under the identity and coverage contract. An internal hash/coverage mismatch or an attempt to append a delta with different identity or coverage is invalid and must refuse mutation. There is no fallback scan.

When tracked coverage changes, Unity targets a new settings hash and generation while the consumer may continue serving the previous, internally valid complete index. `IndexState` therefore exposes producer and consumer settings hashes separately. Their temporary mismatch is `building` while rebuilding and otherwise `lagging`; it is not corruption of the old index. Query results must report the coverage of the consumer generation actually queried.

## Asset

An `Asset` represents one in-scope Unity main asset:

| Field | Meaning |
| --- | --- |
| `guid` | The 32-character lowercase Unity asset GUID and stable primary key. |
| `path` | Exact-cased Unity virtual path. It is mutable and unique in a complete graph. |
| `normalized_path` | NFC `path` transformed with invariant lowercase, used only as a search key. |
| `name` | Protocol v1 uses main asset `Object.name`; protocol v2 derives the basename from `path` without loading the main object. |
| `extension` | Lowercase `Path.GetExtension(path)`, including the leading dot, or an empty string. |
| `main_type` | `<assembly-simple-name>:<System.Type.FullName>` for the main asset type. |
| `importer_type` | The same type-ID form for the managed `Type` returned by `AssetDatabase.GetImporterType(path)`. |
| `labels` | Protocol v1 uses duplicate-free labels in ordinal order; protocol v2 requires an empty array. |
| `node_role` | Protocol v2 only: `resource` or identity-only `reference_target`. Absent in protocol v1. |
| `state` | Always `present`; absence is represented by no Asset record. |

`normalized_path` is derived data and is not unique. Two exact paths can collide after case normalization on a case-sensitive filesystem; `guid` and exact `path` remain authoritative.

`AssetDatabase.GetAssetDependencyHash` is deliberately not exported as an Asset field because it includes transitive dependencies and would force unchanged upstream assets into a delta. A producer may use that hash only in checkout-local reconcile state. The exchange contract represents dependency truth through complete direct edges and payload checksums.

## DependencyEdge

A `DependencyEdge` is a filtered direct edge returned from `AssetDatabase.GetDependencies(source_path, false)`:

```text
source_guid -> target_guid
relation_kind = asset_database_direct
```

Both endpoints must exist in the same final Asset set and pass the selected coverage policy. In protocol v2 only a `resource` may be an edge source; a configured Shader or MonoScript `reference_target` may be a target and has no outgoing edges. Self-edges, duplicate edges, all other code/Shader-family targets, out-of-scope targets, sub-asset identities, and inferred dynamic references are invalid or excluded as defined by coverage.

## Snapshot

A snapshot is the complete resource graph for one generation and always has `sequence = 0` and `snapshot_kind = complete`. Partial snapshots are not publishable.

- `assets.jsonl` is ordered by `guid` using ordinal comparison.
- `edges.jsonl` is ordered by `source_guid`, then `target_guid`, then `relation_kind`, all ordinal.
- Asset GUIDs and exact paths are unique.
- Every edge endpoint exists; no self-edge or duplicate edge exists.
- Empty graphs are represented by two zero-byte payloads, not missing files.

The hash of the exact snapshot `manifest.json` bytes is the generation's sequence-zero chain head.

## Generation and sequence

`generation` is a lowercase RFC 4122 UUID version 4. A producer creates a new value for every full rebuild and never reuses one.

Sequence numbers are local to one generation:

- Every snapshot is sequence `0`.
- The first delta is `0 -> 1`.
- Every later delta is strictly `N -> N+1`.
- A delta never crosses generations.
- A new generation restarts at sequence `0`.

All protocol integers are non-negative IEEE-754 safe integers no greater than `9007199254740991`, so JCS bytes and comparisons remain portable across C#, JavaScript, and other consumers.

During a new generation build, the old complete generation remains queryable. Changes observed while building are persisted by Unity and folded into the new snapshot before publication. No delta is published for the staging generation until its complete snapshot is committed.

## Declarative delta

A delta is one atomic, declarative final-state transaction. `operations.jsonl` supports exactly two record types.

### put_asset

`put_asset` contains a full `Asset`, its complete filtered direct dependency GUID list, and `previous_path`:

- `previous_path = null` requires the GUID to be absent from the base graph and means a new GUID.
- A non-null `previous_path` requires that GUID and exact path to exist in the base graph.
- If `previous_path == asset.path`, the operation replaces metadata and/or dependencies.
- If the paths differ, the same GUID moved or was renamed.
- The dependency list completely replaces all outgoing edges for that GUID; it is not a patch.

### delete_asset

`delete_asset` contains an existing GUID, its exact base `previous_path`, and one reason: `deleted`, `out_of_scope`, or `guid_replaced`. It removes the Asset and every incoming and outgoing edge touching that GUID.

One delta contains at most one operation for a GUID, so a GUID cannot be both put and deleted. Operation line order has no execution meaning. A consumer must:

1. Validate the manifest, payload, base sequence, and previous manifest hash.
2. Validate every operation precondition against the unchanged base graph.
3. Compute the complete final Asset set.
4. Remove edges touching deleted assets and replace outgoing edges for every put asset.
5. Validate final GUID/path uniqueness and all graph invariants.
6. Commit the entire final graph atomically or retain the previous complete graph unchanged.

Because final state is validated as a set, two existing GUIDs can exchange paths in one delta. A same-path GUID replacement is one old-GUID delete plus one new-GUID put. Incoming references to the old GUID are removed and are never transferred automatically; a source only references the new GUID when that source has its own `put_asset` with the new GUID in its complete dependency list.

For deterministic bytes, `operations.jsonl` is serialized by affected GUID in ordinal order; `put_asset` uses its nested Asset GUID. Every `direct_dependency_guids` array is also ordinally sorted. This serialization order does not change the set-based application semantics.

## Manifest hash chain

Manifest bytes are JCS UTF-8 plus LF and do not contain their own hash.

- The snapshot manifest hash is the sequence-zero chain head.
- Every delta manifest contains `previous_manifest_sha256`, which must equal the currently applied head manifest hash.
- The hash of that delta manifest becomes the next head.
- Reapplying the current applied sequence with the same head manifest hash is an idempotent no-op.
- The current applied sequence with a different hash is a fork and is invalid. A sequence older than the current applied sequence is stale and never moves state backward.
- A gap, non-consecutive sequence, wrong previous hash, or delta from another generation is invalid. Consumers never skip forward.

Consumer state retains the snapshot manifest hash, applied sequence, and applied head hash. The immutable snapshot/delta manifests are the chain ledger; the hot atomic state file does not duplicate an unbounded per-sequence array. This avoids rewriting O(N) history for every apply.

Every manifest from sequence 0 through the active produced/applied head remains immutable and readable; individual manifests in an active chain must not be pruned. Compaction creates and publishes a new generation snapshot. Only after producer and consumer state no longer reference the old generation may that old generation be reclaimed as a whole.

## Publication and recovery

The producer publishes immutable artifacts in this order:

1. Write payload temporary files in the destination directory, flush them, and atomically rename them to their final names.
2. Write and flush the manifest temporary file, then atomically rename it.
3. Atomically replace `producer-state.json` so `active` points at the new chain head.

The producer state pointer is the publication commit. Files not reachable from its active generation, snapshot hash, produced sequence, and head hash are orphaned and ignored by consumers. Consumers independently validate a complete chain, apply it to staging state, persist their consumer state, and atomically switch the complete index. A checksum or semantic failure never exposes a partially applied index.

## Producer, consumer, and index state

`producer-state.json` is owned by Unity. Its top-level `settings_hash` is the current tracked target. Its `active` object points to the published generation and that generation's settings hash, snapshot manifest hash, produced sequence, and current head manifest hash. `dirty` is set before or with persisting observed work; `pending_count` is the durable unapplied producer-work count. A new generation may be named by `staging_generation` while the old `active` generation remains available.

`consumer-state.json` is owned by the sidecar. Its `active` object identifies the complete index and its settings hash, applied sequence, snapshot manifest hash, and current head hash.

- `active = null` means there is no published complete snapshot or index owned by that state file.
- A ready producer or consumer has non-null `active`; a null active pointer cannot be queried.
- Producer `active.settings_hash` equals its snapshot manifest value. When phase is `ready`, it also equals the top-level target `settings_hash`; they may differ while a replacement generation is building, has failed, or is awaiting recovery/rollback.
- Producer `produced_sequence = 0` requires `head_manifest_sha256 = snapshot_manifest_sha256`. At sequence N greater than zero, the head equals delta N's actual manifest hash and the complete chain contains every sequence from 0 through N without a gap.
- Consumer `applied_sequence = 0` requires `applied_head_manifest_sha256 = snapshot_manifest_sha256`; at a later sequence its head must equal that delta manifest's actual hash and be reachable through a continuous chain from the snapshot.
- A non-null `staging_generation` is a new, non-reused UUID and differs from the active generation.

`IndexState` is a combined read model. It exposes producer and consumer generations and settings hashes separately; ambiguous single generation or settings fields are forbidden. It also exposes both head manifest hashes, sequences, phases, dirty/pending state, validity failures, freshness, and all applicable `freshness_reasons`.

The process composing `IndexState` determines `producer_availability` as `online`, `offline`, or `unknown`. A persisted producer-state file never proves that Unity is online. A later producer implementation must hold a checkout-local exclusive lease under `Library/ResDB/locks` while active; the state composer may report `online` only after validating that lease for this project instance. A missing/released lease is `offline`; an unreadable or ambiguous lease is `unknown`. Unknown availability is treated conservatively like offline for freshness and can never produce `fresh`.

`producer_generation` and `producer_head_manifest_sha256` describe the producer's published active pointer. `producer_settings_hash` is the current tracked target and can differ during a replacement build, failed build recovery, or pending settings rollback. Consumer generation, settings hash, sequence, and head always describe the complete index actually available for queries.

The flattened IndexState obeys these state invariants before freshness is classified:

- Producer generation, sequence, and head hash are either all null or all non-null.
- `producer_phase = unavailable` requires that producer tuple to be null; verified `online` availability forbids an unavailable producer phase.
- When `has_complete_index = false`, consumer generation, settings hash, sequence, and head hash are all null, and consumer phase is `unavailable`, `building`, or `failed`.
- When `has_complete_index = true`, those four consumer fields are all non-null and consumer phase is not `unavailable`.
- Sequence and head comparisons are made only when producer and consumer generations match.
- Generation and settings mismatch reasons are emitted only when both compared values are non-null. A missing producer active pointer or missing consumer index is represented by its availability/no-index reason rather than a synthetic mismatch.

An inconsistent source state is still reportable, but the composer must include `state_invalid` in both `invalid_reasons` and `freshness_reasons`; it can never silently normalize the contradiction into fresh data.

To avoid combining states from different moments into a false `fresh`, the composer reads producer state A, reads its own consumer state, then reads producer state B. It may report `fresh` only when A and B are byte-identical valid state files. Otherwise it retries or reports `lagging` with `producer_state_changed`. State files are atomically replaced, so partial reads are invalid rather than accepted.

## Freshness

Before classification, the composer builds the complete, duplicate-free `invalid_reasons` array in the fixed order below. It includes validation failures plus derivable failures such as consumer-ahead, equal-sequence head mismatch, and the flattened-state contradictions above. `freshness_reasons` begins with that complete array. Freshness is then computed in this strict priority order:

`coverage_hash_mismatch` means one manifest's embedded settings subset does not recompute to that manifest's `settings_hash`. `coverage_mismatch` means a delta's complete coverage object differs from its generation snapshot/base coverage, including the case where equal settings hashes conceal different coverage bytes.

1. `invalid`: `invalid_reasons` is non-empty, the consumer is ahead of the producer in the same generation, equal generation/sequence has unequal head hashes, or another identity, schema, checksum, chain, sequence, state, or graph invariant fails.
2. Producer offline or availability unknown: `offline_snapshot` when a complete index exists, otherwise `unavailable`.
3. Producer online while a snapshot/index build or reconcile is active: `building`.
4. No complete index: `unavailable`.
5. Generation or settings mismatch, producer dirty, pending work, consumer applying, failed producer/consumer phase, unstable producer-state observation, or sequence lag: `lagging`.
6. Only a verified-online ready producer and consumer with the same generation, settings hash, sequence, and head hash, no dirty/pending work, a stable producer-state read, and no validity failure is `fresh`.

`freshness_reasons` reports every observed condition in the stable order defined by this priority, even when a higher-priority status wins. Offline data is never called fresh. A dirty marker prevents fresh even before the producer advances its sequence.

Within a priority, reasons use this fixed order: schema, project, instance, coverage-hash, coverage, checksum, manifest-chain, sequence, graph, state, consumer-ahead, head-mismatch; then producer-offline or availability-unknown; producer-building, producer-reconciling, consumer-building; no-complete-index; producer-state-changed, generation-mismatch, settings-mismatch, producer-dirty, pending-changes, consumer-applying, producer-failed, consumer-failed, sequence-lag.

## Required validation

Schema validation is necessary but cannot enforce relationships across JSONL records. Producers and consumers must additionally reject:

- duplicate JSON keys or non-JCS bytes, BOM, CRLF, blank JSONL lines, or missing final LF;
- incorrect record counts, byte counts, checksums, file names, or manifest links;
- duplicate or unsorted snapshot GUIDs, paths, labels, dependency lists, or edges;
- duplicate or unsorted delta affected GUIDs or direct dependency GUID arrays;
- dangling/self edges and a path/extension/normalized-path mismatch;
- delta precondition failures, duplicate affected GUIDs, invalid final paths, or invalid final edges;
- protocol, project, instance, settings, coverage, generation, sequence, or state mismatches.

The fixtures under `examples/` cover an empty snapshot, a Texture -> Material -> Prefab -> Scene graph, a move, deletion, GUID replacement without incoming-reference transfer, state pointers, and the complete freshness priority table.

## Out of scope

- Unity enumeration, import callbacks, queue persistence, and generation building.
- SQLite schema, index implementation, sidecar packaging, and MCP tools.
- Recursive dependency materialization, code search, YAML or `.meta` parsing.
- `localFileId`, sub-assets, field-level references, and dynamic string references.
