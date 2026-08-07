# Index Worker Control v1 Contract

Status: accepted Integration B Worker baseline on 2026-07-27.

The v1 request envelope is retained as historical protocol. Document-range
settings integration uses the required handoff in
`resdb-index-worker-request-v2`; see
[Index Worker Attempt Settings Handoff v1](index-worker-attempt-settings-handoff-v1.md).

This contract freezes how one project-local Project Service launches and
controls one external Index Worker after a complete Manifest Reconcile. It
connects the reviewed Stable Reader, Unity YAML Provider, Fact Aggregator, and
immutable generation publisher without activating production maintenance.

It refines `external-source-reference-index-v1.md`. MCP remains read-only and
does not receive this command surface.

## Ownership and process boundary

- One checkout may have one Project Service lease and at most one active Index
  Worker process.
- A service launch lock serializes child-process creation. The child also holds
  an operating-system Worker lock, so a Project Service crash cannot permit a
  second Worker while the first child is still alive.
- Files, resources, Provider attempts, FactBatch messages, MCP tools, and Codex
  sessions never create Worker processes.
- Parser concurrency is a bounded thread pool inside the one Worker.
- The Worker exposes no MCP server, network listener, query API, Unity API, or
  AssetDatabase dependency.
- The request, status, result, locks, staging, logs, SQLite candidates, and
  published generations remain below the selected checkout's
  `Library/ResDB`.

The Project Service lifecycle continues to decide whether a job may start.
Possession of a request file is not bootstrap authority: project initialization
and the first full job still require the visible Unity Window control surface.

## Control documents

The service writes one immutable canonical request:

```text
resdb-index-worker-request-v2
```

It binds:

- one bounded job ID and one canonical UUID-v4 generation;
- one validated Manifest descriptor below the selected run root;
- the exact Reconcile plan and its SHA-256;
- a complete Manifest receipt containing scope, descriptor, record-count, and
  indexed-count bindings;
- an exact logical-to-physical binding for every Manifest root;
- one validated, immutable attempt-settings handoff with independent settings
  and effective-profile hashes plus the pinned settings epoch;
- Parser, queue, FactBatch, input-byte, Working Set, available-memory,
  elapsed-time, heartbeat, and test-delay bounds; and
- whether publication requires `valid_complete` rather than
  `valid_degraded`.

Unknown members, alternate casing, noncanonical JSON, missing final LF,
oversized controls, incomplete receipts, and mismatched plan or Manifest
identities fail closed.

The Worker atomically replaces one status document:

```text
resdb-index-worker-status-v1
```

Status records the job and launch identity, PID, process start time, monotonic
heartbeat sequence, UTC heartbeat time, phase, processed/total records, and
cancellation observation. PID alone is not an owner identity.

The Worker writes one terminal result:

```text
resdb-index-worker-result-v1
```

The result distinguishes `published`, `failed`, and `cancelled`, binds the
requested generation, records active generation before/after publication, and
reports Manifest, Parser, Provider, Aggregator, queue, heartbeat, recovery,
elapsed, and peak Working Set observations.

The active generation pointer remains the publication authority if the service
or Worker crashes after the pointer commit but before the terminal result is
durable.

## Root and filesystem safety

- Worker root bindings must exactly match the normalized Manifest scope root,
  kind, and resolution token.
- Asset roots resolve inside project `Assets`; embedded and accepted local
  Package roots resolve inside project `Packages`; selected Registry roots
  resolve inside project `Library/PackageCache`.
- This isolated POC additionally permits an explicit synthetic binding under
  its own `Library/ResDB/poc/project-service-v1/runs/<run-id>` root.
- Relative path traversal, project-external paths, kind mismatches, missing
  roots, and reparse-point crossings fail before source reads.
- Physical paths never become graph paths. SQLite stores canonical Unity
  logical paths such as `Assets/...` or `Packages/...`.
- The Worker opens source files read-only with delete/write sharing. It never
  modifies Assets, `.meta`, Package manifests/locks/sources, ProjectSettings,
  VCS metadata, hooks, or user configuration.

## Job pipeline

One accepted job runs this sequence:

1. acquire the unique Worker lock and begin heartbeat;
2. delete only accurately marked abandoned Worker staging directories;
3. open and fully validate the Manifest descriptor, path stream, GUID stream,
   payload sizes, hashes, ordering, uniqueness, counts, scope, and receipt;
4. resolve every indexed logical path through the exact root binding;
5. validate the source and `.meta` fingerprints against the Manifest;
6. use the Stable Reader for meta-first identity, streaming source/meta SHA,
   pair sealing, bounded retry, and cancellation;
7. publish each accepted identity to one bounded Fact Aggregator;
8. stream reviewed `.meta externalObjects` and Unity YAML FactBatch messages
   through attempt-scoped provisional staging;
9. hash the same source handle consumed by the Provider, re-read `.meta`, and
   compare the sealed pair before the completion terminal may commit
   provisional facts;
10. seal the complete candidate catalog, validate SQLite and candidate
    completeness, and enforce all hard limits before publication; and
11. copy, validate, commit, and atomically select one immutable generation.

The current full/replacement Worker streams the complete Manifest. Incremental
transaction optimization remains a later measured decision; it cannot weaken
the complete identity/catalog terminal or create one Worker per changed file.

## Aggregator and publication boundary

- All Provider tasks share one bounded Aggregator channel.
- One Aggregator reader owns one SQLite staging writer connection.
- FactBatch boundaries are bounded transport, not graph truth.
- Provider failure or cancellation deletes provisional facts. A structured
  identity cannot validate while its required Provider attempt is open.
- A validated baseline uses one generation-scoped read-only connection for
  last-known-good semantics.
- Queries continue reading the prior immutable generation until the active
  pointer commit. A connection already pinned to the old SQLite file remains
  readable after the switch.
- No failure before the active pointer commit changes the selected generation.
- Immutable old generations are never reclaimed by Worker crash cleanup.

## Cancellation, draining, and pressure

- The service requests cancellation through one project-local signal. The
  Worker observes it at bounded scheduling, stable-read, parser-event,
  Aggregator-backpressure, and pre-publication checkpoints.
- Editor close enters service draining. It does not start a replacement Worker;
  the current bounded job reaches one terminal and later changes remain one
  tail batch.
- Input bytes, Worker Working Set, protected system-memory reserve, and elapsed
  time are independent hard limits.
- A hard-limit failure before publication cancels outstanding work, closes the
  Aggregator, deletes only marked staging, and preserves the previous active
  generation.
- A stuck child that ignores cancellation past the launcher grace period is
  terminated as an exact process tree. A broad process-name kill is forbidden.
- Numeric production defaults remain acceptance-gated. This POC's values and
  synthetic results are observations, not automatic consumer-project limits.

## Required validation

- real external child-process launch from a project-local runtime;
- complete Manifest receipt and exact source-root binding;
- real Stable Reader, `.meta`, Unity YAML Provider, FactBatch, Aggregator,
  SQLite staging, and immutable publication integration;
- one Worker, bounded Parser concurrency, bounded queue, one Aggregator reader,
  and one SQLite writer connection;
- replacement publication while an already-open old SQLite reader remains
  pinned and queryable;
- concurrent launch rejection without creating a second child;
- cooperative cancellation preserving the previous active generation;
- hard input pressure preserving the previous active generation;
- receipt mismatch and source-root escape failing before publication;
- cleanup of one accurately marked abandoned staging directory while an
  unmarked sibling is preserved; and
- all writes remaining below project `Library/ResDB`.

Generated validation reports record fixture counts, normalized Facts, Parser
and Aggregator concurrency, SQLite writer ownership, queue high-water, and
Worker resources. Those observations remain report evidence rather than
tracked production budgets.

## Out of scope

- Unity Window implementation and production Project Service installation;
- production physical-root discovery, Package resolution, exclusions, and
  automatic Watcher-to-Worker scheduling;
- project-local IPC and MCP query-manager reconnection;
- incremental WAL transaction and compaction optimization;
- generation retention/reclamation policy;
- locked production resource budgets; and
- repository-fixture Unity acceptance or representative-project acceptance.
