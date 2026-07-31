# SQLite Read Index Contract

Status: Phase 2 slice 7B contract, version 1.

This contract maps the storage-independent 6A and 6C read semantics onto the
active project-local SQLite generation produced by slice 7A. It is an internal
sidecar contract, not an MCP, JSON-RPC, or command-line protocol.

## Scope

The reader exposes the same four read-only operations as the in-memory proof:

- `Search`
- `Get`
- `Dependencies`
- `References`

It also exposes the 6C response envelope and opaque continuation cursor through
an internal query session. No operation mutates SQLite, consumer state,
producer state, Unity assets, settings, or any other file.

## Active generation selection

Opening a SQLite read index requires one explicit Unity project root. The
reader does not search parent directories, recent projects, user profiles, or
other checkouts.

The open sequence is:

1. load and validate the tracked project identity and coverage settings;
2. atomically read `Library/ResDB/index/consumer-state.json`;
3. validate the consumer owner and sidecar version;
4. require a non-null complete active generation and reject `unavailable`;
5. resolve only
   `Library/ResDB/index/generations/<active-generation>/resdb.sqlite`;
6. reject reparse points, transient SQLite files, missing or extra generation
   entries, schema changes, integrity failures, metadata mismatches, and
   content that does not reproduce the source payload hashes; and
7. keep the validated read-only SQLite connection open for the session.

A `building`, `applying`, or `failed` consumer state may still expose its old
non-null active generation. That complete generation remains queryable. The
phase describes current consumer work; it does not invalidate an independently
validated old active index.

## Immutable session binding

One open index is permanently bound to:

- `project_id`;
- `instance_id`;
- the selected generation's `settings_hash` and complete `coverage`;
- `generation`; and
- `sequence`.

Slice 7B accepts only the sequence-zero databases produced by 7A. Context is
reconstructed from validated SQLite metadata rather than current settings, so
an old complete generation can accurately report its own settings and coverage
while a replacement is being built.

The consumer pointer is not reread by an existing session. An atomic pointer
switch affects only sessions opened afterward. Existing sessions retain their
connection to the old immutable generation, and old generation directories are
not removed by 7B.

## Query semantics

Input validation, matching, graph direction, shortest depth, stable ordering,
not-found behavior, and internal `limit` / `offset` pagination are identical to
`read-query-contract.md`.

In particular:

- Search trims, NFC-normalizes, and invariant-lowercases the query, then uses
  ordinal substring matching against only `normalized_name` and
  `normalized_path`.
- Get accepts only an exact lowercase 32-character Unity GUID.
- Dependencies follows `source_guid -> target_guid`.
- References follows the reverse direction.
- Graph traversal reports each reachable Asset once at its shortest depth,
  excludes the starting Asset, terminates through cycles, and enforces depth
  `1..32`.
- Search ordering is normalized path, exact path, then GUID.
- Graph ordering is shortest depth followed by the same Asset order.
- Page size is `1..200`; the default is 50.

SQLite uses the fixed `RESDB_ORDINAL_V1` collation for every observable text
order. Query result order cannot depend on row insertion order, query plan,
label count, or edge enumeration order.

## Response envelope and cursor

The internal `ReadQuerySession` preserves the 6C successful response surface:

- exact query context and complete coverage;
- immutable items;
- freshness and ordered freshness reasons;
- nullable opaque `next_cursor`; and
- `truncated` equal to whether a next cursor exists.

The version-1 cursor payload, canonical JSON bytes, base64url encoding,
checksum, request hash, and context binding are byte-compatible with the 6C
contract. Page size remains intentionally unbound. A cursor from another
operation, request, project, checkout, settings hash, generation, or sequence
is rejected before a query executes.

## Freshness boundary

Slice 7B does not discover a Unity online lease and does not compose the full
producer/consumer `IndexState`. Therefore `ReadQuerySession.OpenActive`
defaults conservatively to:

```text
freshness = offline_snapshot
freshness_reasons = [producer_availability_unknown]
```

The internal session constructor accepts an already validated immutable
freshness value so the later trusted state composer can reuse this query layer.
That injection point is not a public claim that Unity is online. With the
default state, `require_fresh = true` fails before returning items.

## Required failures

Opening fails closed when:

- project settings or consumer state is absent, invalid, or belongs to another
  project or checkout;
- the consumer has no complete active generation;
- the active path escapes `Library/ResDB`, crosses a reparse point, contains an
  unexpected entry, or has SQLite transient files;
- SQLite application ID, user version, schema SQL, integrity, foreign keys,
  metadata, coverage, counts, canonical Asset content, or edge content does not
  match the active pointer; or
- the sidecar version does not match the consumer state.

Individual operations reject every invalid input defined by 6A. Unknown Get is
a successful zero-item response. Unknown graph roots remain a typed not-found
failure and never produce a partial traversal.

## Acceptance coverage

The sidecar test suite must prove:

- exact context, Search, Get, Dependencies, and References parity;
- NFC search, excluded fields, stable path collisions, labels, and paging;
- shortest-depth traversal and termination through a cycle;
- response envelope, cursor continuation, tamper rejection, and request/context
  binding;
- conservative default freshness and `require_fresh` rejection;
- checkout isolation even when two checkouts share a project ID;
- fail-closed active content validation; and
- an old session opened during replacement build remains pinned and readable
  after the consumer pointer switches.

## Deferred work

Slice 7B does not implement:

- MCP, JSON-RPC, stdio request dispatch, or a public CLI query command;
- producer lease discovery or full `IndexState` composition;
- delta application, sequence greater than zero, change watching, or cleanup of
  old generations;
- fuzzy search, ranking, totals, query timing, full paths, or alternate graph
  paths; or
- cross-platform runtime distribution beyond the 7A win-x64 proof.
