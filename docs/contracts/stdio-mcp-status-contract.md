# Stdio MCP Status Contract

Status: frozen for Phase 4 slice 9A.

This contract defines the first public Model Context Protocol boundary for
UnityResDB. It established the parameterless, read-only status tool and binds
one server process to one explicit Unity project checkout for its entire
lifetime. The implemented 9B query tools and current single-process-per-
checkout lease are defined by `stdio-mcp-query-contract.md`.

## 1. Runtime and transport

The distributed win-x64 sidecar starts the MCP server with:

```text
UnityResDB.Sidecar.exe mcp --project-root <Unity project root>
```

The command accepts exactly one `--project-root` option. Missing, duplicate, or
additional options fail startup. The selected directory must contain `Assets`,
`Packages`, `ProjectSettings`, and a valid tracked
`ProjectSettings/UnityResDBSettings.json` file. The root and settings path must
not cross reparse points.

The server uses the official `ModelContextProtocol` C# SDK 1.4.1 and stdio
transport. It does not start an HTTP server or listen on a network port. MCP
protocol bytes use stdout; diagnostic logging uses stderr. Hosting defaults are
disabled, so startup does not discover `appsettings.json`, command-line
configuration providers, environment-backed configuration, or user secrets.

The project context is loaded once before the host starts and remains fixed.
No tool can select a project, provide a path, execute SQL or shell commands, or
request a rebuild.

After validating the project context, startup acquires an exclusive lease for
that checkout instance. A second process fails with
`project_mcp_already_running` before opening the active SQLite revision.

## 2. Tool surface

Slice 9A exposes exactly one tool:

```text
resdb_status()
```

The tool has no input properties. Its MCP annotations are:

- `readOnlyHint = true`
- `destructiveHint = false`
- `idempotentHint = true`
- `openWorldHint = false`

The tool reads tracked settings, producer state, consumer state, and, when a
consumer active pointer exists, the fully validated active SQLite revision. It
must not call the generation builder, apply deltas, reconcile observations,
write state, create `Library`, or switch an active generation.

## 3. Response schema

The result uses structured content and the following JSON shape. Nullable
fields remain present with `null` when their source state is unavailable.

```json
{
  "status_schema_version": 1,
  "server_version": "0.2.0",
  "transport": "stdio",
  "read_only": true,
  "project_id": "00000000-0000-4000-8000-000000000000",
  "instance_id": "0000000000000000000000000000000000000000000000000000000000000000",
  "settings_hash": "0000000000000000000000000000000000000000000000000000000000000000",
  "coverage": {
    "settings_schema_version": 2,
    "protocol_schema_version": 2,
    "policy": "unity_non_code_refs_v1",
    "roots": ["Assets"],
    "excludes": [],
    "included_main_types": [],
    "excluded_main_types": [],
    "included_text_extensions": [],
    "additional_excluded_extensions": [],
    "reference_target_main_types": [
      "UnityEditor.CoreModule:UnityEditor.MonoScript",
      "UnityEngine.CoreModule:UnityEngine.Shader"
    ]
  },
  "producer": {
    "state": "valid",
    "phase": "ready",
    "dirty": false,
    "pending_count": 0,
    "generation": "00000000-0000-4000-8000-000000000000",
    "sequence": 0
  },
  "consumer": {
    "state": "valid",
    "phase": "ready",
    "generation": "00000000-0000-4000-8000-000000000000",
    "sequence": 0
  },
  "query": {
    "available": true,
    "unavailable_reason": null,
    "generation": "00000000-0000-4000-8000-000000000000",
    "sequence": 0,
    "freshness": "offline_snapshot",
    "freshness_reasons": ["producer_availability_unknown"]
  }
}
```

`project_id`, `instance_id`, and `settings_hash` identify the tracked project,
the current checkout, and the frozen coverage settings. The response never
includes the absolute project root, database path, settings path, or another
host path.

## 4. Producer and consumer state

`producer.state` and `consumer.state` use exactly these values:

- `missing`: the corresponding state pointer does not exist.
- `invalid`: the pointer cannot be parsed, validated, or bound to this project
  and checkout.
- `valid`: the pointer passed its ownership and protocol checks.

Producer phase, dirty state, pending count, generation, and sequence are copied
only from a valid producer pointer. Consumer phase, generation, and sequence
are copied only from a valid consumer pointer. Unknown values are `null`; the
tool does not infer optimistic state.

## 5. Query availability

`query.available` is true only when the consumer pointer is valid, has an
active revision, and `ReadQuerySession.OpenActive` validates and opens that
exact immutable SQLite revision. The reported generation and sequence come
from the opened query session, not from unchecked pointer text.

When unavailable, `query.unavailable_reason` is one of:

- `consumer_state_missing`
- `consumer_state_invalid`
- `consumer_state_without_active`
- `active_revision_invalid`

Unavailable query fields `generation`, `sequence`, and `freshness` are `null`,
and `freshness_reasons` is empty. An available 9A session retains the existing
sidecar rule: without a trusted online lease it reports `offline_snapshot` and
`producer_availability_unknown`; it never claims `fresh` merely because the
producer and consumer pointers currently match.

## 6. Failure and mutation boundary

An invalid startup project or settings file fails server startup on stderr.
After startup, expected state-read failures become conservative `invalid` or
unavailable status instead of triggering repair. Unexpected process failures
remain MCP errors and must not be hidden as valid state.

The status call is observational:

- Against a configured project with no generated state, it does not create a
  `Library` directory.
- Against an active project, the complete file set and SHA-256 hashes beneath
  the project remain unchanged across the call.
- It does not read arbitrary files selected by a client and does not expose an
  absolute host path.

## 7. Acceptance

Slice 9A is accepted only when all of the following pass:

1. The locked sidecar build has zero warnings and errors.
2. Missing-state and active-state no-mutation tests pass.
3. An official SDK `McpClient` launches the real win-x64 sidecar apphost,
   lists exactly `resdb_status`, and invokes it successfully.
4. The full sidecar suite passes against synthetic inactive and active project
   snapshots.
5. Fresh online and project-local offline restore, test, self-contained
   publish, native SQLite, dependency-lock, and license checks pass.
6. The Unity EditMode package suite remains green with no Console errors or
   warnings.
