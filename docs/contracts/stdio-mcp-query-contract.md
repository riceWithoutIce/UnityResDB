# Stdio MCP Query, Batching, and Capacity Contract

Status: accepted implementation contract for Phase 4 slice 9B.

Acceptance evidence is generated under the selected project's
`Library/ResDB/reports/phase4-9b-v1/`. The synthetic capacity gate exercises
the contract's Asset, edge, concurrency, queue, database-worker, connection,
and validation bounds. Run-specific results stay in the generated report.

This contract extends the Phase 4 `resdb_status` stdio boundary with the four
read-only query tools. It maps the already frozen 6C response and cursor
semantics and the 7B SQLite read semantics onto a bounded MCP execution model
that remains viable when a project contains more than 100,000 tracked Assets.

The 100,000-Asset scale is a 9B design and synthetic-capacity baseline. Phase 5
still owns acceptance against a representative real Unity project, its actual
dependency graph, and machine-level latency, CPU, and memory targets.

## 1. Process and project boundary

One MCP client connection starts one stdio server process with one explicit
Unity project root:

```text
UnityResDB.Sidecar.exe mcp --project-root <Unity project root>
```

That process exposes `resdb_status`, `res_search`, `res_get`,
`res_dependencies`, and `res_references` from the same host. A tool, request,
batch member, resource, or AI prompt must never start another sidecar process.

The process remains permanently bound to its validated project and checkout.
It does not become a machine-global daemon, accept a project path from a tool,
listen on a network port, or share an implicit database with another checkout.
The process also acquires an exclusive lease keyed by the checkout instance
ID. A second MCP process for the same checkout fails with
`project_mcp_already_running` before opening a SQLite query session. Different
checkouts may run independently. Multiple Codex tasks that need the same
checkout must use one client/process ownership boundary; a cross-client broker
would require a later reviewed contract.

## 2. Generation query manager

The MCP host owns exactly one singleton `ResDbQueryManager`. Request-scoped
tool instances do not own SQLite connections or open query generations.
`resdb_status` obtains query availability through the same manager and must not
open or validate a second session beside it.

The manager owns:

- one bounded queue of complete MCP tool calls;
- one active database worker;
- at most one open, fully validated `ReadQuerySession` for the current
  consumer active revision; and
- the active revision identity required to decide whether that session can be
  reused.

Before executing an admitted call, the manager observes the project-local
consumer active pointer. If its project, checkout, settings, generation,
sequence, and applied-head identity match the cached session, the manager
reuses that session and does not repeat schema, integrity, count, Asset, or
edge-content validation.

When the active identity changes, one single-flight transition opens and fully
validates the replacement revision before it becomes current. No second thread
may validate the same candidate concurrently. An in-flight call remains pinned
to its old immutable revision. New calls must not fall back to the cached old
revision after observing a missing, invalid, or mismatched new active pointer.

The initial 9B execution limits are:

- one executing database batch per process;
- at most 32 queued MCP query calls; and
- immediate `server_busy` rejection when the queue is full.

The queue stores one bounded batch descriptor per tool call. It must not expand
batch members into unbounded tasks. Cancellation before execution removes or
skips the queued call. Cancellation during SQLite work interrupts the active
command and releases the worker. No query-result cache, full Asset collection,
or caller-count-sized retained collection is allowed.

## 3. Explicit batching

All four query tools are batch-first. Their public input contains a non-empty
`requests` array; a single-resource query uses an array with one member. The
server never waits for unrelated MCP calls to arrive and never applies a time
window to form a hidden micro-batch.

All four tools use structured content and the same MCP annotations as the 9A
status tool: read-only true, destructive false, idempotent true, and open-world
false. None accepts a project root, filesystem path, SQL, command, or build
option.

The initial public limits are:

| Tool | Maximum request members | Additional call limit |
| --- | ---: | --- |
| `res_search` | 16 | normalized query at most 512 UTF-16 code units |
| `res_get` | 128 | exact lowercase Unity GUIDs only |
| `res_dependencies` | 8 | `max_depth` remains `1..32` |
| `res_references` | 8 | `max_depth` remains `1..32` |

The version-1 structured inputs are exactly as follows.

`res_search`:

```json
{
  "requests": [
    { "query": "example", "limit": 50, "cursor": null }
  ],
  "require_fresh": false
}
```

`res_get`:

```json
{
  "requests": [
    { "guid": "00000000000000000000000000000000" }
  ],
  "require_fresh": false
}
```

`res_dependencies` and `res_references`:

```json
{
  "requests": [
    {
      "guid": "00000000000000000000000000000000",
      "max_depth": 1,
      "limit": 50,
      "cursor": null
    }
  ],
  "require_fresh": false
}
```

`query` and `guid` are required. Omitted `limit`, `max_depth`, `cursor`, and
`require_fresh` use the values shown above. Unknown object members are rejected
rather than ignored, so misspelled bounds cannot silently become defaults.

For Search and both graph tools, every member retains its own `limit` and
nullable cursor. Each `limit` remains `1..200`, and the sum of requested limits
in one MCP call must not exceed 200. A cursor is at most 2,048 characters.
`require_fresh` is a call-level boolean, defaults to false, and applies to the
single generation shared by every member.

Duplicate Get GUIDs, duplicate normalized Search requests, and duplicate graph
requests are rejected before any query executes. The purpose of a batch is to
remove repeated MCP, process, generation-validation, and scheduling overhead;
it must not multiply identical work.

`res_get` should use one set-oriented SQLite lookup. Search and graph members
may execute sequentially on the shared connection when preserving their
existing ordering and cursor semantics is clearer than a combined SQL query.
They must never become one concurrent full-table scan or recursive traversal
per member. Results always return in input order, independent of SQLite row or
execution order.

## 4. Response envelope

One successful MCP call returns one versioned query envelope containing the
6C context once and a `results` array in input order:

```json
{
  "query_schema_version": 1,
  "project_id": "00000000-0000-4000-8000-000000000000",
  "instance_id": "0000000000000000000000000000000000000000000000000000000000000000",
  "settings_hash": "0000000000000000000000000000000000000000000000000000000000000000",
  "generation": "00000000-0000-4000-8000-000000000000",
  "sequence": 0,
  "coverage": {},
  "freshness": "offline_snapshot",
  "freshness_reasons": ["producer_availability_unknown"],
  "results": [
    {
      "request_index": 0,
      "items": [],
      "next_cursor": null,
      "truncated": false,
      "error": null
    }
  ]
}
```

Each result preserves the existing operation-specific item semantics. Get
not-found remains a successful zero-item result. An unknown graph root returns
an `asset_not_found` error for that request member without inventing a partial
graph. All successful members and per-member errors still describe the one
top-level generation.

A successful member has `error = null`. A missing graph root has empty `items`,
null `next_cursor`, `truncated = false`, and an error object containing exactly
`code = "asset_not_found"` and a bounded message that contains no host path.

Malformed arguments, an invalid or context-mismatched cursor, unavailable
query state, and a failed `require_fresh` precondition reject the complete call
before any member executes. Corruption, generation drift within the manager,
or an unexpected SQLite failure also fails the complete call; it is not reduced
to a per-member result.

Returned Asset paths remain Unity project-relative. Responses never contain
the project root, database path, runtime path, arbitrary file content, SQL, or
shell output. Public query timing is not added to the 6C envelope in 9B;
capacity-test timing belongs to the acceptance report.

## 5. Cursor and revision behavior

Every cursor keeps the existing binding to project, checkout, settings,
generation, sequence, operation, and normalized request identity. Batch
position is not cursor identity: each member can be continued alone in a later
one-member call with a different page size.

All cursors are validated against the manager-selected session before database
work begins. A consumer pointer switch during a batch does not split the batch
across revisions. A later call may select the new revision, at which point a
cursor from the old generation fails closed.

## 6. Backpressure and work budgets

Result limits bound serialization and MCP payload size but do not by themselves
bound substring scans or recursive graph work. Therefore 9B also requires:

- a maximum queue wait of 5 seconds before `server_busy`;
- a maximum active database time of 10 seconds per complete MCP query call;
- `query_budget_exceeded` when the active database budget is exceeded;
- SQLite interruption when the caller cancels; and
- no increase in worker or connection count as a response to queue pressure.

Only one graph traversal may be active in a process, which follows from the
single database worker. The initial worker count may be raised only by a later
contract revision backed by representative Phase 5 CPU, memory, and latency
measurements.

The current ordinal substring Search can still be CPU-bound at large scale.
Batching is not evidence that its algorithm meets the Phase 5 target. If the
100,000-Asset measurements miss the roadmap latency target, the project must
re-evaluate the search index rather than masking the scan with more parallel
workers.

## 7. Stable error surface

The MCP layer maps expected failures to stable codes without absolute paths or
stack traces:

- `invalid_arguments`
- `invalid_cursor`
- `freshness_required`
- `asset_not_found`
- `query_unavailable`
- `server_busy`
- `query_budget_exceeded`
- `query_failed`

Invalid arguments and invalid cursors never return partial items. Unexpected
exceptions remain protocol errors and are logged only to stderr with the same
project-local logging boundary as 9A.

## 8. Read-only and isolation boundary

Query calls do not build or reconcile an index, apply deltas, mutate SQLite,
write state, create a missing `Library`, or modify Unity resources, `.meta`
files, settings, snapshots, or consumer pointers. Manager state and queue state
are process memory only. Any acceptance report or diagnostic log is disposable
generated data beneath the selected checkout's `Library/ResDB`.

## 9. 9B acceptance

Slice 9B is accepted only when all of the following pass:

1. Official SDK clients list all five read-only tools and exercise scalar
   one-member and maximum-size batch inputs against the real stdio apphost.
2. Tool responses reproduce the 6C/7B result, ordering, depth, freshness, and
   cursor contracts and do not expose absolute paths.
3. A deterministic sidecar-only capacity fixture contains at least 100,000
   Assets and 500,000 direct dependency edges. Its construction is outside the
   timed query interval and does not require Unity or AssetDatabase.
4. A load run submits at least 128 concurrent calls, including valid, invalid,
   cancelled, and over-capacity work. The process admits no more than one
   active and 32 queued calls, rejects overflow deterministically, and drains
   without retained caller-count-sized state.
5. Instrumentation proves one MCP process per checkout, one active SQLite session and
   connection, one full validation per active revision, and one active database
   command. A pointer switch proves exactly one replacement validation.
6. The generated report records dataset counts, environment, server/runtime
   versions, batch sizes, completion and rejection counts, validation and
   connection counts, queue high-water mark, p50/p95/max server time, process
   CPU time, peak working set, post-drain working set, and graph depths.
7. The report is written only beneath
   `Library/ResDB/reports/phase4-9b-v1/` and is removable with the rest of
   `Library/ResDB`.
8. Online and fresh project-local offline build/test/publish, the Unity
   EditMode suite, and Console error/warning checks remain green.

The synthetic capacity fixture proves structural bounds and catches runaway
process, queue, connection, validation, CPU-concurrency, and response growth.
It does not replace Phase 5 measurements on a real 100,000-plus-resource Unity
project.

## 10. Deferred work

9B does not add:

- a machine-global or project broker shared by independent stdio clients;
- hidden cross-call batching or request-result caching;
- more than one database worker or a SQLite connection pool;
- fuzzy, token, trigram, FTS, or embedding search;
- public timing, total-count, full-path, or alternate-graph-path fields;
- a write tool, arbitrary file access, SQL, shell commands, or project switch;
  or
- real-project scale approval, which remains Phase 5 and GitHub Issue #10.
