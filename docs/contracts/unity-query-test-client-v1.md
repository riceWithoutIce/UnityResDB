# Unity Query Test Client v1

Status: frozen for Integration C-5

Package target: `0.3.0-preview.1`

Report suite: `integration-c5-v1`

## 1. Purpose and authority

The Unity Window Query tab is a bounded diagnostic client for the production
Project Query Manager. It can issue only `search`, `get`, `dependencies`, and
`references` requests and can write only diagnostic reports below the current
checkout's `Library/ResDB` directory.

Running a query does not initialize the project, start the Project Service or
Index Worker, enqueue index work, wait for freshness, parse a source file, or
write a database. A missing service or generation fails as a query result. The
Window does not retry by starting or repairing another capability.

## 2. Batch input contract

One Run button action creates exactly one pipe request containing the complete
batch. Empty lines are removed and remaining lines are NFC-normalized and
trimmed before validation.

| Operation | Maximum members | Member input | Additional bounds |
| --- | ---: | --- | --- |
| Search | 16 | one non-empty search term, at most 512 characters | total result limit `member_count..200` |
| Get | 128 | one exact 32-character lowercase non-zero GUID | at most one result per member |
| Dependencies | 8 | one exact 32-character lowercase non-zero GUID | depth `1..32`; total result limit `member_count..200` |
| References | 8 | one exact 32-character lowercase non-zero GUID | depth `1..32`; total result limit `member_count..200` |

Duplicate normalized members fail before transport. For paged operations, the
single total limit is distributed deterministically across members while
preserving a minimum page size of one. Integration C-5 does not accept an input
cursor; returned cursors and truncation state remain visible in the report.

`require_fresh` is exposed only as a read precondition. It never waits for or
requests a newer generation.

## 3. Main-thread and process boundary

Input normalization and request serialization are bounded in-memory work on
the button event. Pipe connect, framing, response read, validation, result
rendering, and report file I/O run on a background task. The button returns
without waiting for connection or database work.

The Window permits one active diagnostic run. Cancel signals the active pipe
operation and closes its connection; it does not send an index cancellation
command. Window close also requests cancellation and never blocks while the
background task drains.

The client creates no process, worker, SQLite connection, or per-member pipe.
One run uses one transient pipe connection and converges on the one project
Query Manager owned by the Project Service.

## 4. Transport and validation

The client uses the existing `resdb-query-ipc-request-v1` and
`resdb-query-ipc-response-v1` schemas on
`unity-resdb-v1-<instance_id>`. Each frame is a four-byte little-endian length
followed by canonical UTF-8 JSON. Request and response limits remain 1 MiB and
8 MiB respectively.

Every request repeats `project_id`, `instance_id`, and `config_hash`. The
client verifies the echoed request ID, response canonical form, fixed project
identity, generation envelope, member indexes, operation-specific item shape,
declared result bounds, and truncation/error consistency before accepting a
result. Remote stable errors remain stable; malformed responses become
`query_failed`, and connection failures become `query_unavailable`.

## 5. Reports

Every started run attempts to write both canonical JSON and Markdown to:

`Library/ResDB/reports/integration-c5-v1/runs/<run-id>/`

The report records:

- run status, operation, request members, batch/depth/limit settings, and
  `require_fresh`;
- elapsed microseconds plus request and response byte counts;
- project/config identity, selected generation, candidate status,
  `analysis_complete`, freshness, and freshness reasons;
- every returned dependency/reference/search/get object, per-member errors,
  returned cursor, truncation state, graph depth, and relation types; and
- a bounded public failure code and message for failed or cancelled runs.

Reports never include an absolute project, source, database, runtime, auth, or
provider-credential path. Report creation is fail-closed beneath the canonical
project `Library/ResDB` root and does not modify `Assets`, `.meta`, `Packages`,
`ProjectSettings`, VCS files, or user-level Codex configuration.

## 6. Acceptance method

Integration C-5 is accepted only when automated tests prove canonical and
bounded wire compatibility, exact batching, background return, cancellation,
report isolation, and complete object/depth reporting. Ordinary Package tests
and the production Sidecar/Project Service gates must remain green.

Synthetic integration fixtures stay below the selected output project's
`Library/ResDB`. They may not create a live external configuration, trigger a
first full index, start Unity or AssetDatabase, or mutate project/user MCP
configuration.

User-driven lifecycle, recovery, automatic maintenance, cold/warm budgets, and
representative-project scale are separate acceptance surfaces. Their concrete
project identities, endpoints, process IDs, generations, hashes, run IDs, and
performance measurements remain in ignored reports or external acceptance
records, not in this tracked contract.
