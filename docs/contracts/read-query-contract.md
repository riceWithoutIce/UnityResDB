# In-Memory Read Query Contract

Status: Phase 2 slice 6A contract, version 1.

This contract freezes the database-independent query semantics that are first
proved by an in-memory implementation. It is an internal POC contract, not an
MCP wire protocol.

## Scope

The query index is constructed from exactly two inputs:

1. one fully validated, immutable snapshot containing the complete Asset set
   and complete direct DependencyEdge set; and
2. the generation identifier assigned to that complete snapshot.

The index derives project, checkout, settings, coverage, and sequence from the
snapshot rather than accepting an independently assembled context. A 6A input
is a complete static snapshot, so its sequence is always `0`.

Validation and immutability are preconditions. The query implementation does
not read Unity assets, reconstruct Unity semantics, repair incomplete data, or
fall back to another project or generation.

The implementation exposes four read-only operations:

- `Search`
- `Get`
- `Dependencies`
- `References`

No operation mutates the snapshot, session, project, or filesystem.

## Session binding

A query session is permanently bound to all of these values:

- `project_id`
- `instance_id`
- `settings_hash`
- `generation`
- `sequence`
- the complete effective `coverage` object

These values describe the snapshot actually queried. They are not selected per
request and cannot be replaced while retaining the same session. Results expose
the same session context so a caller can identify their exact project,
checkout, coverage, generation, and sequence.

Every paged query returns that context on its page. `Get` returns a result
object containing the same context plus `found` and the Asset when present, so
not-found does not lose session identity.

An index must defensively own or copy the collections it queries. Later changes
to caller-owned collections must not alter an existing session's results.

## Asset identity and graph direction

Asset identity is the lowercase 32-character Unity GUID. Exact-cased `path` is
an asset attribute, while `normalized_path` is its NFC invariant-lower search
key.

A direct edge has this direction:

```text
source_guid -> dependency target_guid
```

`Dependencies` follows outgoing edges. `References` follows incoming edges.
The starting asset is never included in its own result.

## Search

`Search` accepts one non-empty text value plus internal pagination arguments.
Leading and trailing whitespace is removed first. The remaining text is
normalized to Unicode NFC and transformed with invariant lowercase.

An Asset matches when the normalized query is an ordinal substring of either:

- `name` after NFC and invariant-lower normalization; or
- the stored `normalized_path`.

No other field participates in 6A search. In particular, GUID, exact `path`,
extension, main type, importer type, labels, record state, and dependency data
are not searched. Search has no relevance score or ranking.

Exact `path` and extension are not independently distinguishable search fields:
`normalized_path` is derived from the full exact path and therefore contains
its extension. Text present in those values can still match through
`normalized_path`; there is no separate case-sensitive path or extension
matching rule.

## Get

`Get` accepts one exact lowercase 32-character Unity GUID. It does not normalize
uppercase input and does not accept a path or other locator.

It returns an explicit result containing the session context, a `found` flag,
and the matching Asset when present. Not-found has `found = false` and no Asset;
it is a valid query outcome rather than an empty or synthetic Asset.

## Dependencies and references

Both graph operations accept:

- one exact lowercase 32-character starting GUID;
- `max_depth`, in the inclusive range `1..32`; and
- internal pagination arguments.

An unknown starting GUID produces an explicit not-found result.

Traversal is breadth-first. Each reachable Asset appears at most once and is
reported at its shortest depth from the starting Asset. Direct neighbors have
depth 1. Cycles do not re-add the starting Asset or any previously reached
Asset. Traversal stops after `max_depth`; nodes beyond that depth are absent.

The result contains each reached Asset and its shortest `depth`. Full paths,
all alternate paths, and predecessor chains are not part of 6A.

## Stable ordering

All comparisons are ordinal. Results never depend on source collection,
dictionary, or edge enumeration order.

Search results are ordered by:

1. `normalized_path` ascending;
2. exact `path` ascending; and
3. `guid` ascending.

Dependencies and References results are ordered by:

1. shortest `depth` ascending;
2. `normalized_path` ascending;
3. exact `path` ascending; and
4. `guid` ascending.

The exact path and GUID tie-breakers are required because normalized paths need
not be unique on every supported filesystem.

The query snapshot rejects duplicate exact paths, so the GUID comparison is a
defensive final total-order tie-breaker after the exact-path uniqueness
invariant. The observable collision case in 6A is distinct exact paths that
normalize to the same value.

## Internal pagination

Search, Dependencies, and References use integer `limit` and `offset` after the
complete stable ordering is determined:

- default `limit` is 50;
- valid `limit` is `1..200`;
- `offset` is zero-based and must be non-negative;
- an offset at or beyond the result count returns an empty page; and
- a page reports whether another offset exists.

Pagination is correct because the session snapshot is immutable. Across pages,
the same request and session must produce no duplicates, omissions, or order
changes.

`limit` and `offset` are 6A in-process API details. They do not define the later
MCP request shape, cursor encoding, or wire compatibility.

## Required failures

The implementation rejects a request before returning partial results when:

- a GUID is not exactly 32 lowercase hexadecimal characters;
- Search text is empty after normalization;
- `max_depth` is outside `1..32`;
- `limit` is outside `1..200`;
- `offset` is negative; or
- the supplied snapshot is null or does not satisfy the graph invariants needed
  to build one immutable session.

Invalid input and not-found are distinct outcomes.

## Acceptance tests

The fixed 6A query execution paths must prove all of the following from a
supplied snapshot without invoking AssetDatabase, file, SQLite, sidecar, or
network access. The Unity test fixture may use the existing settings parser to
construct the already-validated snapshot identity before a query index exists;
the index and every query operation remain independent of those services.

- Get resolves an exact lowercase GUID, returns not-found for an absent GUID,
  and rejects uppercase or malformed GUIDs.
- Search matches `name` and `normalized_path` using NFC invariant-lower ordinal
  substring semantics.
- Search does not match only because the query occurs in GUID, main type,
  importer type, labels, record state, or dependency data. Exact path and
  extension follow the normalized-path qualification above.
- Search ordering remains identical when source Asset order is permuted and
  when two Assets share a normalized path.
- Dependencies follows outgoing edges and References follows incoming edges.
- Both traversals report shortest BFS depth, enforce `max_depth`, exclude the
  starting Asset, suppress duplicates, and terminate on cycles.
- Graph ordering remains identical when source edge order is permuted.
- `limit` and `offset` produce consecutive pages with no duplicates or
  omissions, including empty and beyond-end pages.
- Every result retains the exact project, instance, settings, generation,
  sequence, and coverage values of its session.
- Two snapshots with different project, instance, settings, generation, or
  coverage values cannot share or substitute query state.
- An empty valid snapshot supports Search pagination and Get not-found without
  manufacturing results.

## Deferred work

The following are explicitly outside 6A:

- selecting or reading a snapshot beneath `Library/ResDB`;
- producer-state, manifest, payload checksum, canonical JSONL, or graph
  validation;
- consumer state, IndexState, producer availability, freshness composition, or
  `require_fresh` behavior;
- opaque cursors or any MCP request, response, error, or transport schema;
- SQLite, sidecar packaging, generation staging, and atomic database switching;
- snapshot delta application and incremental index maintenance;
- fuzzy search, tokenization, relevance ranking, or additional searchable
  fields; and
- full dependency paths or alternate reference chains.

The later disk reader must deliver the validated immutable snapshot and bound
session context required here. SQLite and MCP implementations may preserve
these query semantics, but they must define their own storage and wire
contracts rather than treating 6A `limit` and `offset` as public protocol.
