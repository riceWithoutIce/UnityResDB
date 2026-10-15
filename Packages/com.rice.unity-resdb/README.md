# Unity ResDB

Unity ResDB is a generic Editor-only UPM package that builds a project-isolated
Unity resource index for dependency and reverse-reference queries.

Version `0.3.0-preview.1` uses external `.meta` files plus allowlisted Unity YAML
as its production fact source. The route keeps source parsing, indexing, SQLite
writes, and MCP queries off the Unity main thread. Protocol-v1 and legacy
AssetDatabase exports remain read-compatible where documented, but they cannot
start a production build.

## Architecture

Project initialization and the first external full index are explicit actions
in `Tools > Unity ResDB > Project Control`. Installation and tracked settings do
not start work.

After initialization, one project-local Project Service owns:

- bounded root watchers and authoritative reconciliation;
- at most one external Index Worker;
- stable source/meta reads and allowlisted YAML parsing;
- one bounded Aggregator and one SQLite writer during publication;
- immutable generation publication with old-reader continuity;
- one Query Manager, one validated read-only SQLite connection, and one bounded
  query queue; and
- Editor-session supervision, pause/resume/cancel, and idle/draining shutdown.

Every generated control record, runtime, lock, report, staging database, and
published generation stays below the consuming checkout's `Library/ResDB`.
Source assets, `.meta`, Package files, ProjectSettings, VCS metadata, user-level
MCP configuration, and model-provider credentials are outside the generated
state boundary.

Each source attempt is provisional until stable identity, parser/provider
completion, Aggregator validation, SQLite validation, and immutable publication
succeed. Cancellation, hard pressure, receipt mismatch, source drift, timeout,
or provider failure commits no partial Facts and preserves the previous active
generation. The default production contract requires a complete candidate.

The package does not bundle a limits profile derived from one consumer project.
Representative-project limits and any alternate degraded-publication or
coverage-filter policy require an explicit generic, versioned design. Large
source files are never split, rewritten, reimported, or modified to manufacture
an acceptance result.

## Query surface

The project-level MCP surface is read-only and batch-first:

- `resdb_status`
- `res_search`
- `res_get`
- `res_dependencies`
- `res_references`

The tools never initialize, refresh, reconcile, build, repair, or write the
database. `require_fresh` is a fast read precondition and never waits for a new
generation. One fixed-project stdio bridge per client converges on the shared
Query Manager instead of opening its own database or worker.

The Unity Window Query tab exposes the same Search/Get/Dependencies/References
operations as bounded diagnostics. Pipe I/O and report writing run off the main
thread, one active diagnostic can be cancelled, and JSON/Markdown reports stay
below `Library/ResDB/reports`.

## Consumer project setup

Create one immutable workspace-local release from the development checkout:

```powershell
& '<package-root>\Tools~\resdb-mcp\scripts\Publish.ps1' `
  -ReleaseId '<safe-release-id>'
```

Install the published package through the local UPM path
`<release-root>/package/com.rice.unity-resdb`. Install and optionally select the
matching prebuilt Runtime without an SDK, restore, build, or source checkout:

```powershell
& '<release-root>\package\com.rice.unity-resdb\Tools~\RuntimeInstall\Install-ClientRuntime.ps1' `
  -ReleaseRoot '<release-root>' `
  -ProjectRoot '<unity-project-root>' `
  -Activate
```

Publication never selects or mutates a consumer. Runtime installation validates
the complete release and copies only immutable Runtime bytes below the explicit
consumer's `Library/ResDB/runtime`; it does not initialize the project, start the
Service, or index assets.

Then:

1. Open `Tools > Unity ResDB > Project Control`.
2. Initialize the project and review its roots, excludes, and providers.
3. Explicitly run the first full index.
4. Configure the managed project-level `unity_resdb` Codex block from the MCP
   tab when read-only tool access is required.

After the first complete external generation, the Service may start for an
existing index, perform startup reconciliation, and coalesce watcher changes
into bounded follow-up work. It never edits Unity source assets.

Use the project-local cleanup scripts with an explicit `-ProjectRoot` to remove
only ResDB-owned generated paths. Do not register the bridge in a user profile
or relocate generated runtime state into a user directory.

## Development and validation

The repository-owned Unity fixture consumes the package through a local
`file:` dependency and enables the Editor test assembly. Use
`Tools > Unity ResDB > Fixture Tests` for the ordinary package gate. The
explicit large-capacity assembly is a separate approval gate and an unexpected
skip fails validation.

Project Service, Stable Reader, YAML Provider, Fact Aggregator, Sidecar, and MCP
contract suites use synthetic projects below the selected fixture's
`Library/ResDB`. They must not initialize or mutate a consumer project.

Concrete run IDs, generations, endpoints, process IDs, machine identities,
dataset hashes, consumer asset paths, and live performance measurements belong
only in ignored `Library/ResDB` reports or external acceptance records. They are
not package documentation or defaults.

See [Documentation~/index.md](Documentation~/index.md) and the repository
contracts under `docs/contracts` for the frozen protocol and safety boundaries.
