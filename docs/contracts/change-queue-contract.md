# Persistent Change Observation Queue Contract

Status: Phase 3 slice 8A contract, queue schema version 1.

This contract freezes how the Unity Editor records `AssetPostprocessor.OnPostprocessAllAssets`
observations before any incremental graph work is attempted. Slice 8A persists observations and
marks producer state conservatively. It does not read final AssetDatabase facts, merge changes,
publish a delta, consume or acknowledge queue entries, or advance a generation sequence.

This queue is intentionally a protocol-v1 transport. Package 0.2.0 production
uses protocol v2 and does not write v2 observations into these batches. A
relevant v2 callback writes a sticky bulk dirty fence instead and routes to an
authoritative rebuild. The example and static filtering rules below describe
legacy v1 queue compatibility, not the v2 producer path.

## Ownership and layout

The main Unity Editor process is the only queue writer. Asset import worker processes must not
write this queue. All queue data is checkout-local:

```text
<unity_project_root>/Library/ResDB/
  state/producer-state.json
  watch/pending/
    <batch-id>-<sha256>.json
```

`batch-id` is a lowercase RFC 4122 UUID version 4. `sha256` is the lowercase SHA-256 of the exact
stored batch bytes. A committed batch is immutable. A writer must use a create-new temporary file
in `watch/pending`, flush it to disk, and atomically rename it to the final filename. It must never
replace an existing batch.

Every path operation must remain beneath the selected project's `Library/ResDB`, and the writer
must reject symbolic links, junctions, or other reparse points below that boundary. No queue file,
temporary file, lock, or status file may resolve through a user-global directory, another checkout,
or a network path.

## Batch object

Each callback that has at least one retained observation, or that must force bulk reconciliation,
produces one batch validated by `change-queue.schema.json`. Its complete shape is:

```json
{
  "record_type": "change_observation_batch",
  "queue_schema_version": 1,
  "protocol_schema_version": 1,
  "producer_version": "0.2.0",
  "batch_id": "12345678-1234-4abc-8def-1234567890ab",
  "project_id": "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c",
  "instance_id": "77609e4220cd6f3be50af2fbff5a49ecbb2866da495901cdf2ed3260d8ad36a5",
  "settings_hash": "4cc307e00ae188b5729539e42a8a9d72b450aef8ba8c6fc664b5e77bd35ca1ae",
  "base_active": null,
  "imported": ["Assets/Art/Example.mat"],
  "deleted": [],
  "moved": [],
  "event_count": 1,
  "requires_bulk_reconcile": false,
  "reasons": []
}
```

The identity fields bind a batch to one producer version, protocol version, project, checkout, and
effective target settings hash. They match the producer state written by the dirty fence.
`base_active` is either null or the complete active pointer from that same state, including its
generation, settings hash, snapshot manifest hash, produced sequence, and head manifest hash.

The batch does not contain Asset, DependencyEdge, importer, main type, label, GUID, dependency, or
delta facts. Callback paths are observations, not authoritative resource state.

## Byte and filename format

- The object is serialized with JCS (RFC 8785) after all strings are normalized to Unicode NFC.
- The file is UTF-8 without a byte-order mark and ends with exactly one LF byte.
- Duplicate keys, unknown fields, non-JCS bytes, CRLF, and a missing or extra final LF are invalid.
- Integers are non-negative IEEE-754 safe integers no greater than `9007199254740991`.
- The SHA-256 filename suffix is computed over the complete stored bytes, including the final LF.
- The filename batch ID must equal the canonical object's `batch_id`.
- The filename is lowercase and has the exact form `<uuid-v4>-<64-lowercase-hex>.json`.

Directory enumeration order, filename order, filesystem timestamps, and callback arrival time have
no merge semantics. Pending batches form an unordered observation set for a future final-state
reconciliation.

## Callback normalization

The callback adapter performs no `Refresh`, `ImportAsset`, `SaveAssets`, `SaveAndReimport`, resource
load, GUID lookup, dependency extraction, or other AssetDatabase fact read. It only normalizes the
four callback arrays. The five-argument Unity callback's `didDomainReload` value is not itself
resource-change evidence because the queue is already durable across reloads.

### Paths

- Paths use exact-cased Unity virtual paths with forward slashes and NFC strings.
- Only canonical `Assets` or concrete `Packages/<package-id>` paths are accepted.
- Absolute paths, backslashes, empty segments, `.` or `..` segments, control characters, and
  wildcards are invalid callback evidence. The batch must set `requires_bulk_reconcile=true` and
  include `invalid_callback_path`; an invalid path must not be serialized as a normal observation.
- `imported` and `deleted` retain only paths inside the current configured roots and outside the
  configured excludes.
- A move is atomic and is retained when either endpoint is inside that scope. Both endpoints are
  stored, including an endpoint outside the scope, so moving into or out of scope cannot be lost.
  A move with both endpoints outside the scope is discarded.

### Static hard exclusions

Code, script, Shader, Shader include, ShaderGraph, VFX Graph, compiled plugin, the other static
hard-excluded extensions in `unity_non_code_v1`, and configured `additional_excluded_extensions`
are not ordinary queue candidates.

- An imported or deleted path with one of these excluded extensions is discarded.
- A move whose two endpoints both have excluded extensions is discarded.
- If exactly one move endpoint has an excluded extension and the other endpoint is a retained
  candidate, the atomic move is kept with both paths. This is observation metadata needed to detect
  a transition; it does not make the excluded endpoint an indexed resource.
- Type- and importer-based exclusions are not evaluated in the callback. They require final
  AssetDatabase facts and belong to a later merge slice.

### Arrays and moves

- Null callback arrays are treated as malformed evidence, not as empty arrays.
- `movedAssets[i]` and `movedFromAssetPaths[i]` form one `{from_path,to_path}` record.
- Unequal move-array lengths set bulk reconciliation with `move_array_length_mismatch`; unmatched
  endpoints are not guessed or emitted as imported/deleted observations.
- Exact duplicate imported paths, deleted paths, and move pairs are removed within the batch.
- `imported` and `deleted` are independently sorted with ordinal comparison.
- `moved` is sorted by `from_path`, then `to_path`, using ordinal comparison. A move from a path to
  the same exact path is invalid callback evidence and requires bulk reconciliation.
- An endpoint may also occur in imported or deleted. Slice 8A preserves those categories and does
  not infer final state from callback ordering.

An empty callback with no bulk reason creates no batch and does not mutate producer state, including
a domain-reload-only callback after code or Shader paths have been statically excluded. Startup
recovery validates the durable batches and dirty fence instead of treating every reload as lost work.

## Counts and bulk threshold

`event_count` equals:

```text
imported.Count + deleted.Count + moved.Count
```

A move pair counts as one event. Reasons do not increase `event_count`. The JSON Schema checks the
field type and bounds; the equality above is a required semantic validation.

`producer-state.json.pending_count` counts committed pending batch files, not individual events.
During the dirty-fence window it also includes the one reserved in-flight batch described below.
After a successful batch commit it must equal the exact number of validated committed batch files
under `watch/pending`.

The slice 8A bulk threshold is 1024 events. Before committing a candidate batch, the writer sums
`event_count` across all validated pending batches plus the candidate. A total greater than 1024
sets `requires_bulk_reconcile=true` and adds `event_threshold_exceeded`. A total of exactly 1024
does not cross the threshold. Crossing the threshold never permits the writer to omit or truncate
the current canonical batch. After a validated pending batch already requires bulk reconcile,
later callbacks do not append more detailed batches: the durable marker requires a final scan of
the declared roots and therefore already covers subsequent final state. The Editor remains dirty
and the existing marker remains immutable until a later slice acknowledges that reconcile.

`reasons` is duplicate-free and ordinally sorted. It is empty exactly when
`requires_bulk_reconcile=false`; a true flag requires at least one reason.
The closed reason set is `base_active_mismatch`, `counter_overflow`,
`directory_path_observed`, `event_threshold_exceeded`, `invalid_callback_path`,
`move_array_length_mismatch`, `pending_batch_invalid`, `pending_count_mismatch`, and
`settings_changed`.

## Producer-state commit order

The queue and producer state are separate atomic files, so correct ordering is the transaction
boundary. For one retained callback batch, the writer must:

1. Load and validate producer state and all existing pending batch filenames and bytes.
2. Generate the complete canonical candidate bytes and final filename without writing the batch.
3. Atomically replace producer state as a dirty fence. Bind it to the currently loaded target
   settings while preserving staging generation, last error, and the complete active pointer.
   Preserve its phase unless an already mismatched ready target must conservatively become
   `reconciling`; set `dirty=true` and reserve exactly one additional pending batch with
   `pending_count = previous pending_count + 1`.
4. Atomically create the immutable batch at its final content-addressed filename.
5. Re-enumerate and validate pending batches, then atomically replace producer state so
   `pending_count` equals the exact committed batch count. Keep `dirty=true`.

Both producer-state replacements use compare-and-swap semantics against the exact previously read
state. A stale writer must fail rather than overwrite a newer state. The active generation,
produced sequence, and head hash never change in slice 8A.

The dirty fence must commit before the batch. A batch must never be visible while producer state is
still clean. The final count replacement must never clear dirty. A future slice may clear dirty only
after authoritative reconciliation, publication, and acknowledgement; slice 8A has none of those
operations.

## Failure and recovery semantics

Every partial state is conservative:

| Observed state after interruption | Required interpretation |
| --- | --- |
| Dirty fence committed, batch absent | Reserved observation may have been lost; force future bulk reconciliation. |
| Temporary file present, final batch absent | Ignore it as a batch, preserve it as fault evidence, and force future bulk reconciliation. |
| Batch committed, final producer count stale | Recompute the committed batch count and force future bulk reconciliation before any clearing of dirty. |
| Producer count differs from committed valid batch count | Force future bulk reconciliation. |
| Filename ID/hash disagrees with canonical contents | Invalid queue evidence; force future bulk reconciliation. |
| Unknown file, duplicate batch ID, invalid schema/JCS, wrong identity/settings, or unsafe path | Invalid queue evidence; force future bulk reconciliation. |
| Batch `base_active` differs from another pending batch or current active | The observation spans producer bases; force future bulk reconciliation. |
| Counter addition would exceed the safe-integer limit | Do not wrap or commit normally; force future bulk reconciliation with `counter_overflow`. |

Recovery may count and validate immutable batches, but it must not delete, repair, rewrite, consume,
or acknowledge them in slice 8A. A valid prefix or subset does not justify ignoring invalid queue
evidence. Any ambiguity prevents a clean/fresh producer state.

If the initial dirty-fence replacement itself cannot be persisted, the callback must not write a
batch. The producer enters a sticky failed/unavailable condition for the current Editor session and
must complete startup reconciliation before it can later prove online/fresh. Logging and continuing
with the prior clean state is forbidden.

The previous immutable active generation remains queryable throughout these failures. Dirty or
pending observations affect freshness, not the internal validity of that older complete graph.

## Frozen 8B merge boundary

The 8B queue consumer treats callbacks as an affected-path candidate set and reads final Unity
facts only after an Editor quiet window. It must compare those facts with the active base graph and
derive the declarative `put_asset` and `delete_asset` set defined by the snapshot/delta protocol.

The later merge must at least preserve these outcomes:

- repeated imports collapse to final metadata and complete outgoing dependencies;
- `A -> B -> C` for one GUID becomes one put with base `previous_path=A` and final path `C`;
- create then delete with no base or final asset is a no-op;
- moving into or out of configured scope becomes a put or `out_of_scope` delete;
- replacing one GUID with another at the same path becomes `guid_replaced` delete plus new put;
- directory moves use base-prefix and final AssetDatabase reconciliation rather than guessed child
  moves; and
- all delta operations remain set-based, at most one per GUID, and ordinally sorted by GUID.

These rules explain why 8A retains cross-scope move pairs. Ordinary non-bulk consumption is now
defined by the [incremental reconcile contract](incremental-reconcile-contract.md); directory moves,
ambiguous recovery states, and bulk batches remain deferred to 8C.

## Required 8A validation

Tests for the eventual implementation must cover:

- NFC, exact casing, ordinal sorting, duplicate removal, path rejection, and hard exclusions;
- move pairing, cross-scope moves, malformed arrays, domain-reload-only no-op, and the exact 1024
  threshold;
- exact JCS bytes, LF, filename ID/SHA binding, create-new immutability, and project isolation;
- fault injection after the dirty fence, temporary write, atomic batch commit, and final count update;
- stale producer-state compare-and-swap rejection;
- count mismatch, invalid batch, orphan temporary file, active/settings mismatch, and safe-integer
  overflow all remaining dirty and requiring future bulk reconciliation; and
- zero changes creating neither a batch nor a producer-state mutation.

## Out of scope

- AssetDatabase final-state reads, GUID resolution, dependency extraction, or event coalescing.
- Queue consumption, acknowledgement, deletion, compaction, or garbage collection.
- Delta models, delta files, manifest-chain advancement, or producer sequence advancement.
- SQLite updates, sidecar delta application, MCP changes, Git/SVN hooks, or FileSystemWatcher.
- Clearing producer dirty state or declaring the observed changes fresh.
