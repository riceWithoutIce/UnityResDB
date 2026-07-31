# UnityResDB

UnityResDB is a project-isolated resource index for AI-assisted Unity asset discovery and reference queries.

Version 0.3.0-preview.1 uses external `.meta` plus allowlisted Unity YAML as
its production indexing route. Project initialization and the first full index
remain explicit Unity Window actions. After that gate, one project-local
Project Service owns Watcher/Reconcile, at most one Index Worker, and one
read-only Query Manager with one SQLite connection. Per-task Codex stdio
bridges converge on that manager instead of opening databases or workers.
Shader and MonoScript remain searchable incoming-reference targets, while
opaque binary resources remain searchable nodes.

The five project-level MCP tools are read-only and batch-first. They never
initialize, refresh, reconcile, build, repair, or write the database. Generated
runtime, index, report, and control state stays beneath the consuming project's
`Library/ResDB`. See the [external-source reference index contract](docs/contracts/external-source-reference-index-v1.md)
and [Project Query Manager contract](docs/contracts/project-query-manager-v1.md).

Representative-project acceptance is a separate, evidence-gated phase. It
records cold/warm source coverage, Parser/Provider/Worker resources, automatic
maintenance, recovery, and bounded query coexistence in ignored
`Library/ResDB` reports or external acceptance records. It does not modify
consumer assets, approve a coverage filter, or authorize general production
activation; see the [roadmap](docs/ROADMAP.md).

## Repository layout

- `Packages/`: reusable UPM package sources, including `com.rice.unity-resdb`.
- Repository-owned Unity fixture: local development and validation host.
- `docs/`: architecture decisions and the delivery roadmap.

See [the roadmap](docs/ROADMAP.md) for scope, phases, and acceptance criteria. Frozen protocol contracts live under [docs/contracts](docs/contracts).
