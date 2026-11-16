# UnityResDB

UnityResDB is a project-isolated resource index for AI-assisted Unity asset discovery and reference queries.

The current development route reads external `.meta` and supported Unity YAML,
publishes complete Base reference results, and leaves detailed semantics for
optional future enrichment. As of 2026-11-03, the first bounded Material and
Animation build, publication, Unity query, and normal shutdown have passed in
a real project. This is a two-resource milestone; full-project coverage,
performance, and release acceptance remain open. See the
[current project status](docs/PROJECT_STATUS.md) for completed work and remaining goals.

Project initialization and the first full index remain explicit Unity Window
actions. One project-local Project Service owns at most one external Index
Worker and the published-generation query service. Lightweight client bridges
use that service rather than opening databases or starting workers. Generated
runtime, index, report, and control state stays beneath the consuming project's
`Library/ResDB`.

The current formal MCP bridge exposes read-only `resdb_status` and
`res_get_base`. Real MCP-consumer acceptance remains separate from the successful
Unity queries. Legacy Search/Get/Dependencies/References operations are retired;
resource search and dependency traversal remain product goals for the new route.
Queries never initialize, build, refresh, repair, or write the database.
Freshness is explicitly unobserved for the accepted Base milestone, and no
enrichment job is created.

The [roadmap](docs/ROADMAP.md) separates the current Base route from historical
graph contracts and earlier performance experiments. Representative-project
coverage, automatic maintenance, recovery, query coexistence, and performance
require their own evidence; earlier results do not automatically validate the
new route.

## Repository layout

- `Packages/`: reusable UPM package sources, including `com.rice.unity-resdb`.
- Repository-owned Unity fixture: local development and validation host.
- `docs/`: architecture decisions and the delivery roadmap.

See [the roadmap](docs/ROADMAP.md) for scope, phases, and acceptance criteria. Frozen protocol contracts live under [docs/contracts](docs/contracts).
