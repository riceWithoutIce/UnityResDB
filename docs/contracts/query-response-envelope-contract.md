# Query Response Envelope, Cursor, and Freshness Contract

Status: Phase 2 slice 6C contract, version 1.

This contract freezes the storage-independent response surface layered over one
validated, immutable query generation. It does not define JSON-RPC, MCP tools,
SQLite, delta application, producer leases, or network transport.

## Session boundary

A query session owns exactly one `IUnityResDBReadIndex`. Its identity and
coverage come from that index and cannot be replaced for the lifetime of the
session. Freshness is observed when the session opens and remains immutable
with the selected generation. A caller that needs current producer state opens
a new session.

Opening a published session:

1. reads and validates the project-local active snapshot;
2. observes producer state before and after the immutable snapshot read;
3. builds the read index only from that snapshot; and
4. classifies freshness from the selected producer state, current tracked
   settings, explicit producer availability, and A/B stability.

A changed or unreadable second producer-state observation does not invalidate
the already validated old generation. It prevents `fresh` and contributes the
`producer_state_changed` reason. A later request may reopen and select the new
state.

## Common response envelope

Every successful `Search`, `Get`, `Dependencies`, and `References` response
contains:

- `project_id`, `instance_id`, `settings_hash`, `generation`, and `sequence`;
- the complete `coverage` for the generation actually queried;
- `freshness` and the complete ordered `freshness_reasons` array;
- an immutable `items` array;
- nullable `next_cursor`; and
- `truncated`, which is true exactly when `next_cursor` is non-null.

`Get` returns zero or one Asset in `items` and never returns a cursor.
Dependency and reference items contain the Asset plus its shortest traversal
depth. The starting Asset is not returned.

The envelope does not claim a total result count, relevance score, alternate
graph paths, or query timing. Those fields are not needed to continue a page
and are not frozen by 6C.

## Opaque cursor

Clients treat a cursor as an opaque string. Offset is no longer part of the
public query surface.

The version-1 cursor is a base64url canonical JSON payload followed by `.` and
the lowercase SHA-256 of the exact payload bytes. The payload is canonical
UTF-8 JSON followed by one LF and contains exactly:

- `cursor_schema_version`;
- `operation`;
- `project_id`, `instance_id`, `settings_hash`, `generation`, and `sequence`;
- `request_hash`; and
- the next positive `offset`.

`request_hash` is SHA-256 over a canonical operation identity. Search binds the
trimmed, NFC, invariant-lower query. Graph operations bind direction, exact
GUID, and `max_depth`. Page size is intentionally not bound, so a caller may
change `limit` while continuing the same stable result order.

The decoder rejects malformed or non-canonical base64url, checksum mismatch,
unknown members or versions, an invalid operation, non-positive or oversized
offset, and any context or request mismatch. A cursor from another project,
checkout, settings hash, generation, sequence, operation, search query, graph
root, or depth cannot continue the current request.

The checksum detects accidental damage and ordinary cursor editing. It is not
an authentication mechanism or security boundary. Project isolation is
provided by the session identity and project-local storage boundary.

## Freshness subset

Slice 6C evaluates the states observable before a sidecar exists. Producer
availability is an explicit input with exactly `online`, `offline`, or
`unknown`; a persisted state file alone never proves online availability.

The possible response values are:

- `fresh`: verified online, stable ready producer; selected active identity
  matches the query generation and current tracked settings; no dirty or
  pending work;
- `building`: verified online producer in `building` or `reconciling` while a
  complete old generation remains queryable;
- `lagging`: complete generation exists, but producer state changed, target
  settings differ, dirty or pending work exists, or the producer failed;
- `offline_snapshot`: complete generation exists but producer availability is
  offline or unknown.

Reader or graph corruption fails closed before a query session is returned and
therefore does not become a successful `invalid` envelope. `unavailable`
likewise remains an open-session failure because no complete index exists.
The full sidecar `IndexState` will add consumer phases, sequence lag, chain
validation, and the complete Phase 0 `invalid` / `unavailable` surface.

Reasons use the Phase 0 order for the observable subset:

1. `producer_offline` or `producer_availability_unknown`;
2. `producer_building` or `producer_reconciling`;
3. `producer_state_changed`;
4. `settings_mismatch`;
5. `producer_dirty`;
6. `pending_changes`;
7. `producer_failed`.

All observed reasons are returned even when a higher-priority freshness value
wins. Offline or unknown availability can never produce `fresh`.

## `require_fresh`

Every operation accepts `require_fresh`, default false. When false, a complete
`building`, `lagging`, or `offline_snapshot` generation remains queryable and
reports its exact identity and coverage.

When true, the session executes only when freshness is exactly `fresh`.
Otherwise it throws a typed freshness-required error containing the observed
freshness and ordered reasons; it does not return partial items or mutate any
state.

## Deferred work

Slice 6C does not implement:

- producer online lease discovery outside the Editor process;
- consumer state, delta chains, or complete `IndexState` composition;
- SQLite generations or sidecar lifecycle;
- MCP request/response serialization or error codes;
- cursor signing, encryption, persistence, or cross-generation continuation;
- query timing, totals, full paths, or alternate graph chains; or
- any resource, settings, snapshot, or state mutation.
