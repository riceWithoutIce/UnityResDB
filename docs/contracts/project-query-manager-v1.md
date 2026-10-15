# Project Query Manager v1 Contract

Status: accepted isolated Integration C-3 contract and connected to the
production host by Integration C-4. Neither gate activates production indexing.

## 1. Purpose

The Project Query Manager is the only database query owner for one Unity
checkout. It lets multiple Codex stdio MCP processes query one immutable
external-source generation without multiplying SQLite sessions, database
workers, index workers, or heavy services.

The process topology is fixed:

```text
Codex session A -> stdio MCP bridge A --\
                                      +-> project named pipe
Codex session B -> stdio MCP bridge B --/        |
                                                   v
                                     one Project Query Manager
                                     one bounded queue
                                     one database worker
                                     one read-only SQLite connection
```

An MCP bridge is a protocol adapter only. It does not open SQLite, parse source
files, observe the filesystem, own an Index Worker, or control Project Service
lifecycle.

## 2. Project and transport binding

The v1 local transport is a Windows `.NET System.IO.Pipes` named pipe. Its name
is deterministically derived from the 64-character lowercase `instance_id` and
uses an explicit protected DACL granting only the Project Service Windows user.
The pipe carries a medium-integrity `NoWriteUp` mandatory label so a normal
Codex process can connect when Unity and its child Project Service are elevated;
low-integrity clients remain excluded. It is neither a TCP endpoint nor a
global cross-project daemon.

Every request repeats and validates all three project identity values:

- canonical UUID-v4 `project_id`;
- 64-character lowercase `instance_id`; and
- 64-character lowercase `config_hash`.

The manager rejects a request unless that identity exactly matches the fixed
Project Service identity. The pipe name alone is not authorization and cannot
select another project.

Messages use one four-byte little-endian length prefix followed by canonical
UTF-8 JSON. Requests are limited to 1 MiB and responses to 8 MiB. Unknown,
missing, duplicate, non-canonical, or out-of-bound fields fail closed. A client
has at most one request in flight on one connection. The broker has at most
eight listeners; the accepted initial service configuration uses four.

The request schema is `resdb-query-ipc-request-v1` and contains exactly:

```json
{
  "config_hash": "<sha256>",
  "instance_id": "<sha256>",
  "operation": "search",
  "project_id": "<uuid-v4>",
  "request_id": "<uuid-v4>",
  "requests": [],
  "require_fresh": false,
  "schema": "resdb-query-ipc-request-v1"
}
```

Responses use `resdb-query-ipc-response-v1`, echo the request ID, and contain
exactly one success result or one bounded stable error. They never expose an
absolute project, database, runtime, or source path.

## 3. Manager ownership and capacity

One Project Query Manager owns:

- one FIFO queue with at most 32 waiting complete calls;
- one database worker, regardless of caller or batch count;
- one active validated generation session;
- one private, non-pooled, read-only SQLite connection; and
- process-memory-only queue and metrics state.

Queue wait is limited to five seconds and returns `server_busy`. Active work for
one complete call is limited to ten seconds and returns
`query_budget_exceeded`. Caller disconnect or cancellation removes queued work
or interrupts active SQLite work. Pressure never adds a worker, connection, or
per-request cache.

The limits apply to a complete batch, not independently to every member. The
manager does not retain a caller-count-sized result collection after a call
completes.

## 4. Immutable generation selection

Before the first query on a revision, the manager validates the active pointer,
immutable generation shape and marker, manifest/database identity and SHA-256,
SQLite application/schema metadata, `integrity_check`, foreign keys, and
validated candidate metadata. File hashing and SQLite validation honor the
active call cancellation budget.

One successful validation opens one query session and one read-only connection.
Later calls reuse that session while the active control document remains
identical. A replacement pointer causes one new full validation and session
open; the old session is disposed only at the manager's serial dispatch
boundary.

A query already using an old immutable generation remains pinned to it while a
replacement is staged or published. No query reads a staging database or a
partially published generation. A cursor is bound to project, config,
generation, operation, and normalized request identity, so an old-generation
cursor fails after the manager selects a replacement.

Invalid or missing active state returns `query_unavailable`; it never falls
back to an unverified cached generation.

## 5. Read-only operations and batching

The only operations are:

- `resdb_status` / wire operation `status`;
- `res_search` / wire operation `search`;
- `res_get` / wire operation `get`;
- `res_dependencies` / wire operation `dependencies`; and
- `res_references` / wire operation `references`.

The four query operations are batch-first. A one-resource call still contains
one member. The limits are 16 Search members, 128 exact lowercase GUID Get
members, and eight graph members. Search and graph result limits total at most
200 per complete call; page size is `1..200`, graph depth is `1..32`, and a
cursor is at most 2,048 characters. Duplicate normalized work and unknown
fields are rejected before database execution.

Get uses one set-oriented lookup and preserves input order. Search and graph
members execute serially on the shared connection. Graph traversal reports
shortest depth and stable order. Forward dependencies retain relation kinds,
including `shader`, `script`, `prefab_source`, `serialized`, and
`meta_external_object`; missing and built-in targets remain explicit. Reverse
references return only indexed project sources. Identity-only Shader and
MonoScript nodes and opaque binary nodes preserve the source-index coverage
contract.

Every successful query envelope reports the fixed project/config identity,
generation, candidate status, `analysis_complete`, freshness, and member
results. A degraded generation has `analysis_complete = false`; consumers must
not present it as complete coverage.

Status counters are generation-bound projections with distinct units.
`asset_count` is `count(*)` from `assets`; `evidence_count` is the number of
rows in `reference_evidence`; and `edge_count` is the number of distinct
resource-relation rows materialized in `reference_edges`. Multiple evidence
rows may support one `(source_guid, target_guid, relation)` edge, so
`evidence_count` may exceed `edge_count`. Numeric disagreement between those
units is not corruption and does not change completeness or freshness.

## 6. Freshness and error boundary

`require_fresh` is read-only precondition logic. When freshness is not `fresh`,
it fails before opening a cold SQLite session, waiting for a worker generation,
or executing a query. It never triggers refresh, reconcile, build, repair,
migration, compaction, or service startup.

The stable public error codes are:

- `invalid_arguments`;
- `invalid_cursor`;
- `freshness_required`;
- `asset_not_found`;
- `query_unavailable`;
- `server_busy`;
- `query_budget_exceeded`; and
- `query_failed`.

Messages are bounded and omit absolute paths and stack traces. Expected remote
errors cross the bridge without changing their code. Invalid transport or
unexpected service responses become a bounded `query_failed` or
`query_unavailable` MCP error.

## 7. MCP bridge boundary

`UnityResDB.Sidecar mcp-bridge --project-root <root>` loads only the canonical
project-local external configuration, verifies that it belongs to the selected
checkout, exposes the five read-only MCP tools, and forwards calls to the pipe.

Multiple Codex sessions may each own one stdio bridge. This is acceptable
because the bridges do not acquire the legacy MCP database lease and do not own
SQLite or indexing. They converge on the same pipe and the same project Query
Manager. No bridge may create `Library/ResDB/index`, `state`, or `export`, or
modify any existing file as a side effect of status or query calls.

MCP is never a write or lifecycle control surface. Setup, first full indexing,
manual full/incremental work, pause/resume, cancel, and MCP configuration remain
separate Unity Window responsibilities under the external control contract.

## 8. Lifecycle behavior

The production Project Service creates the Query Manager only after validating
its fixed project configuration and acquiring the one-checkout lease. Editor
close stops an idle service and its broker immediately. A busy service enters
draining, completes or fails already admitted work within its budgets, rejects
new work, closes bridge connections, disposes the query session, and exits. A
bridge reconnects on a later call after the Project Service restarts; it cannot
start the service itself.

Integration C-4 selects `mcp-bridge` in the installed project launcher and adds
explicit Window Configure/Validate/Repair/Remove controls for the project-level
Codex block. Project initialization and first-full indexing remain explicit
Window actions. See `production-project-runtime-v1.md` for the integrated host,
runtime, and acceptance boundary.

## 9. Acceptance evidence

The accepted isolated gate requires:

1. Project Service contracts pass with one worker/connection, a 32-call queue,
   four concurrent pipe clients, replacement pinning, cold freshness fast-fail,
   project identity rejection, and bounded frame sizes.
2. Two official MCP SDK clients launch two independent stdio bridge processes,
   list the same five annotated read-only tools, and call all five through one
   fake project broker.
3. Bridge execution leaves the project-local file inventory and hashes
   unchanged and creates no database, state, export, Unity resource, `.meta`,
   ProjectSettings, user Codex config, auth, or provider credential file.
4. Tests start neither Unity nor AssetDatabase and do not activate production indexing.
