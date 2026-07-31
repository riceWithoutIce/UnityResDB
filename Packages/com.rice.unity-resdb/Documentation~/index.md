# Unity ResDB

Unity ResDB is a generic Editor package. The consuming Unity project owns its
tracked identity and coverage settings; all generated exports, indexes, state,
locks, logs, reports, and runtime distributions remain beneath that checkout's
`Library/ResDB`.

## Current production route

Version `0.3.0-preview.1` reads external `.meta` files and allowlisted Unity YAML
through a stable-reader and bounded Parser/Provider pipeline. A complete
Manifest receipt binds exact roots and source identities. One external Worker
streams provisional Facts through one bounded Aggregator and SQLite writer,
validates the candidate, and atomically publishes an immutable generation.
Existing read sessions remain pinned to their selected old generation during a
replacement build.

Project initialization and the first full index require visible Unity Window
authority. Installation, settings, MCP calls, Editor-open supervision, and file
watcher hints cannot cross that gate. After the first complete generation, one
project Service may reconcile startup and watcher changes while preserving the
single-Worker boundary.

Every source or `.meta` failure, cancellation, hard-resource stop, timeout,
receipt mismatch, or publication failure preserves the previous generation and
commits no partial Facts. The production default requires a complete candidate.
The package does not ship consumer-derived limits or a consumer-specific
degraded-publication profile.

## Query and MCP boundary

One project Query Manager owns one bounded call queue, one database worker, and
one validated read-only SQLite connection. It serves `resdb_status`,
`res_search`, `res_get`, `res_dependencies`, and `res_references` through
lightweight fixed-project stdio bridges.

The public tools are read-only. They accept no project switch, filesystem path,
SQL, shell command, build request, or repair request. `require_fresh` fails fast
when the selected generation is not fresh; it does not wait for indexing.

## Project isolation

- Project identity and checkout identity are explicit and validated.
- Generated paths are ownership-checked below `Library/ResDB`.
- Runtime and MCP configuration are project-local.
- Source assets, `.meta`, Packages, ProjectSettings, VCS files, and user
  credentials are not generated-state locations.
- One checkout cannot discover or reuse another checkout's database implicitly.
- A second heavy service or database owner for the same checkout fails closed.

## Validation evidence

Synthetic contract suites validate canonical formats, stable reads, parser and
provider semantics, failure atomicity, immutable publication, query behavior,
backpressure, cancellation, recovery, and project isolation. Explicit capacity
fixtures validate structural bounds separately from representative-project
performance.

Run-specific counts, timings, hashes, process identities, endpoints, and
consumer datasets remain in ignored project-local reports or external
acceptance records. Tracked Package documentation describes contracts and
capabilities only.

See the repository contracts for the external-source parser, Index Worker,
Project Service, query manager, MCP, Unity Window, and large-project acceptance
boundaries.
