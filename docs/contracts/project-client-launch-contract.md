# Project Client Launch And Distribution Contract

Status: frozen for Phase 4 slice 9C on Windows `win-x64`.

This contract defines how Codex discovers and launches one read-only Unity
ResDB stdio process for one explicit Unity checkout. It does not change the
query, freshness, batching, or capacity contracts frozen in 9A and 9B.

## 1. Ownership boundary

The repository that owns the Unity checkout also owns its Codex client
configuration at `.codex/config.toml`. Installation and acceptance must not
add, edit, or remove MCP entries in a user profile, machine-wide registry, or
another checkout.

All generated client state remains beneath the selected Unity project:

```text
<project-root>/Library/ResDB/
  runtime/
    Start-UnityResDBMcp.ps1
    active-runtime.json
    <versioned distribution>/
      runtime-manifest.json
      UnityResDB.Sidecar.exe
      ... self-contained runtime files
  client-acceptance/
  reports/phase4-9c-v1/
```

Deleting that checkout's `Library/ResDB` removes its runtime, launcher state,
acceptance homes, logs, reports, and databases. No daemon, listener, shared
connection pool, or machine-global database remains.

## 2. Client configuration

Codex launches the project-local PowerShell entry point over stdio.
The launch arguments contain exactly one explicit `-ProjectRoot`; the launcher
then invokes:

```text
UnityResDB.Sidecar.exe mcp --project-root <validated project root>
```

The checked-in templates assume the AI workspace root is the Unity project
root. A repository whose Unity host is nested may substitute that one
project-relative prefix. Templates must
not contain an absolute checkout path.

The Codex template belongs in `.codex/config.toml`. Its relative launcher and
project paths resolve from the active project working directory. The ResDB
entry exposes only these tools:

- `resdb_status`
- `res_search`
- `res_get`
- `res_dependencies`
- `res_references`

No client entry may contain an HTTP URL, user directory, database path, SQL,
shell supplied by a model, build command, refresh command, or alternate
project selector. One checkout permits one active ResDB stdio process. A
second Codex session attempting to launch the same checkout fails with
`project_mcp_already_running` before SQLite is opened. No hidden broker or
shared daemon is introduced; multi-session sharing is deferred.

ResDB is independent of the model provider selected by Codex. Project config,
publication, and acceptance must not pin a provider, copy an API key, read
Codex authentication data, or persist credentials in generated evidence. A
real-model smoke test uses the current Codex provider through the normal Codex
session boundary.

## 3. Runtime publication

The tracked publish tool produces a `win-x64` directory-style self-contained
distribution beneath the consuming project's `Library/ResDB/runtime`. It must
continue to pass the locked .NET runtime, MCP SDK, SQLite native library,
license, PE architecture, and dependency checks from 7A and 9A.

After those checks pass, publication writes a versioned
`runtime-manifest.json`. The manifest contains only relative file names,
lengths, and lowercase SHA-256 hashes, sorted ordinally. It also records the
server version, runtime identifier, and fixed entry point. The manifest itself
is immutable after publication.

The stable `active-runtime.json` pointer contains:

- `active_runtime_schema_version = 1`;
- `server_version = "0.2.0"`;
- `runtime_identifier = "win-x64"`;
- a project-local directory relative to `Library/ResDB/runtime`;
- `manifest_file = "runtime-manifest.json"`; and
- the lowercase SHA-256 of that manifest.

The pointer is committed only after the distribution and manifest validate.
An online or offline-validation publish may be selected, but the selected
directory must remain inside the same checkout. A failed publish never points
clients at a partial distribution.

## 4. Launcher validation

`Start-UnityResDBMcp.ps1` writes no normal output before the sidecar starts;
stdout is reserved for MCP frames. Diagnostics go to stderr and failures exit
non-zero.

Before execution the launcher must:

1. resolve and validate the explicit Unity project root without creating a
   missing `Library`;
2. require the active pointer beside the launcher under that project's
   `Library/ResDB/runtime`;
3. reject unknown fields, rooted paths, `.` or `..` segments, reparse points,
   wrong schema/version/RID, and paths escaping the project-local runtime;
4. verify the active pointer's manifest SHA-256;
5. verify the manifest's exact field shape and ordinal inventory, then require
   the sidecar entry point/assembly, deps/runtime config, .NET host, and native
   SQLite startup files with the recorded lengths and no reparse points; and
6. require exactly one `UnityResDB.Sidecar.exe` entry.

Publication computes SHA-256 for every distributed file once and records the
full set in the immutable manifest. The launcher re-hashes that small manifest
selected by `active-runtime.json`, validates every recorded path
syntactically, and performs filesystem checks on the fixed startup-critical
set. Enumerating or re-hashing the full trusted distribution on every AI
session would add avoidable startup I/O without creating a signature or trust
boundary: a writer able to replace runtime files can also replace an unsigned
manifest and pointer. Full inventory, length, and file-hash checks remain
publication and acceptance evidence rather than repeated session work.

The launcher never scans another checkout, a package cache, `PATH`, a user
runtime directory, or sibling runtime candidates as a fallback. Discovery is
only the validated project-local active pointer.

## 5. Acceptance

Slice 9C is accepted only when all of the following pass:

1. The generic Codex template contains no absolute path or URL and maps to the
   five-tool, project-bound stdio command.
2. Each project-scoped config resolves only to its explicit Unity project and
   project-local `Library/ResDB` launcher.
3. Online and fresh project-local offline publication both produce a verified
   self-contained runtime, manifest, launcher, and active pointer.
4. The official MCP SDK launches through the stable PowerShell entry point,
   lists exactly five read-only tools, and successfully calls status plus a
   bounded query without leaking an absolute path.
5. Codex independently loads the repository `.codex/config.toml` and the
   portable `codex.config.toml` template from isolated project-local
   acceptance homes and recognizes their exact command, arguments, and enabled
   tools.
6. At least one actual Codex session calls `resdb_status` through the project
   configuration using the current Codex provider. Client version, elapsed
   time, tool name, bounded result identity, and failure output are recorded;
   provider credentials are not copied or recorded.
7. Hashes and existence state for the user-level Codex `config.toml` and
   `auth.json` files are unchanged before and after acceptance.
8. A second client process for the same checkout fails before opening SQLite;
   processes for different checkout instance IDs cannot select each other's
   database or runtime. All temporary client homes and reports remain below
   the selected checkout's `Library/ResDB`.
9. Sidecar online/offline tests, self-contained publish validation, Unity
    EditMode tests, and Unity Console error/warning checks remain green.

Generated evidence is written only to
`Library/ResDB/reports/phase4-9c-v1/`. It is not committed and does not replace
the Phase 5 representative large-project performance report.

## 6. Deferred work

9C does not add a user-level installer, automatic client registration, shared
daemon, network transport, online freshness lease, cross-platform runtime,
single-file/trim/AOT publication, write tool, index build tool, or real-project
scale approval.
