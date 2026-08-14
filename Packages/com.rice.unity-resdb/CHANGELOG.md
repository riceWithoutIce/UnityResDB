# Changelog

## [0.3.0-preview.1] - 2026-07-27

- Approve the external `.meta` plus allowlisted Unity YAML route for Project Service integration after the Provider-to-Aggregator gate passed.
- Add isolated parser selection, stable-reader/meta identity, Unity YAML Provider, and single-writer Fact Aggregator POCs with locked dependencies and project-local generated state.
- Validate the reviewed Golden corpus through Provider, bounded FactBatch transport, SQLite staging, and immutable generation publication while preserving the old active reader under failure and hard pressure.
- Add the isolated Project Service lifecycle POC with explicit bootstrap gates, single-service and single-worker ownership, bounded tail coalescing, draining, and PID/start-identity/heartbeat recovery contracts.
- Add bounded recursive-root Windows Watcher hints with source/meta pairing, quiet-window sealing, deterministic operation collapse, and sticky full-Reconcile promotion under capacity, event-rate, directory, overflow, error, or invalid-path pressure.
- Add compact path/GUID Manifest streams, fixed-chunk external sorting, completeness receipts, targeted/subtree/full overlay, and identity-first delete, move, path-exchange, GUID, Package, and scope reconciliation contracts.
- Add the isolated external Index Worker control contract, real Stable Reader/Provider/Aggregator/SQLite publication pipeline, monotonic process heartbeat, unique Worker launch/ownership locks, bounded Parser concurrency, cancellation and hard-pressure rollback, owned staging recovery, and old-generation reader continuity.
- Preserve monotonic partial Worker and Aggregator metrics in failed and cancelled results, and add unit-explicit Stable Reader, ordinary Provider execution/source/bridge, all runtime SQLite writer transaction, and heartbeat performance observations in result v3.
- Coalesce same-phase Worker heartbeat progress in memory while retaining periodic and transition-triggered durable status publication.
- Batch currently available Aggregator messages into bounded SQLite transactions while preserving message order, attempt atomicity, cancellation rollback, and logical-operation versus physical-commit metrics.
- Separate the Stable Reader production class library from its executable discovery, fixture, report, options, and CLI validation harness while retaining the production assembly identity.
- Add the explicit Project Control Window with project-bound initialization, three fixed nonblocking command slots, bounded read-only service status, and strict separation from the legacy AssetDatabase producer.
- Add the isolated Project Service control adapter with Unity Editor session identity, atomic fixed-slot claim/ack recovery, explicit first-full/manual control dispatch, PID/start-time close detection, idle stop, busy draining, and bounded canonical status publication.
- Add the isolated project Query Manager with one bounded queue, database worker and validated read-only SQLite connection, immutable-generation replacement pinning, current-user named-pipe transport, and batch-first query dispatch.
- Add the lightweight `mcp-bridge` mode and official SDK acceptance proving two independent Codex stdio bridges can list and call all five read-only tools through one project broker without creating or modifying index state.
- Add the production Sidecar Service host, external Manifest scan/Worker publication path, one hosted Query Manager, bounded Editor supervisor, verified project-local runtime selection, and idle/draining shutdown behavior.
- Connect the production host to at most 16 fixed-buffer root Watchers, perform one offline-interval full reconcile after each host start, conservatively widen quiet-window batches to full reconciliation, and coalesce changes during a Worker into one bounded tail without creating Unity command acknowledgements.
- Switch the installed launcher from the historical direct SQLite MCP mode to `mcp-bridge`, and add explicit Window Configure/Validate/Repair/Remove actions for only the project-level Codex managed block.
- Publish Stable Reader, YAML Provider, Fact Aggregator, and Project Service as embedded production DLLs while preserving their standalone POC executables and strict duplicate-output failures.
- Add bounded Search/Get/Dependencies/References controls to the Window Query tab; one button action emits one batch request while pipe connect, response validation, and report I/O remain off the Unity main thread.
- Add query cancellation plus complete JSON/Markdown diagnostics with elapsed time, generation/completeness/freshness, every returned object, graph depth, relation type, per-member error, cursor, and truncation state under `Library/ResDB/reports/integration-c5-v1`.
- Allow a non-elevated medium-integrity Codex bridge to reach the same-user Project Service when Unity is elevated by creating only the protected current-user pipe handle under a medium-integrity token; the Service, Query Manager, database ownership, and process lifetime remain unchanged.
- Validate user-driven lifecycle, supervisor recovery, startup reconciliation,
  old-generation readability, bounded watcher maintenance, and source
  restoration in the repository-owned fixture.
- Keep concrete cold/warm runs and representative-project evidence in generated
  or external acceptance records rather than Package source.
- Remove consumer-derived limits profiles from the generic Package boundary.
- Add package-registered production build-profile selection to Project Control
  with canonical compare-and-swap requests, capacity confirmation, bounded
  request/claim admission, read-only acknowledgement state, and fail-closed
  Supervisor startup before the first complete index.

## [0.2.0] - 2026-07-23

- Require protocol/settings v2 for production builds while retaining protocol-v1 read compatibility.
- Add disk-backed staged enumeration, metadata, dependency extraction, and bounded external merge paths without loading main Unity objects for names or labels.
- Add Shader and MonoScript reference-target nodes with no outgoing dependency edges.
- Add persistent project-local activation, pause, and resource-limit gates that survive Domain Reload and require explicit resume or retry.
- Add working-set, private-byte, managed, Unity-allocation, system-memory, record, byte, and dependency-array limits.
- Add bounded checkpoint/staging retention and stale-recovery cleanup after a successful publication.
- Reapply retention when restoring an active attempt and clean recovery data on startup when `ready` committed before the previous Editor could clean up.
- Add schema-v3 SQLite graph validation, schema-v1/v2 rebuild behavior, bounded sidecar input reads, and a fail-fast one-MCP-process lease per Unity project.
- Separate the ordinary Unity gate from the explicit producer-capacity test and fail on any unexpected skip.
- Add the Phase 5 measurement-only cold/warm harness with an isolated shadow snapshot/SQLite generation, bounded Editor work, stage/API/resource telemetry, first-query readiness, cancellation, and production/configuration fingerprint guards.
- Shorten Unity-side atomic temporary names and Phase 5 workspace IDs to preserve the same containment guarantees without crossing Unity 2022 Windows path limits.

## [0.1.0] - 2026-07-21

- Add the Editor-only package and test assembly boundaries.
- Add deterministic repository-fixture validation.
- Add strict project settings, JCS serialization, identity hashes, and `unity_non_code_v1` filtering.
- Add a budgeted in-memory snapshot kernel with complete-scope AssetDatabase oracle tests.
- Add quiet-window Editor scheduling with compile/import/Play Mode and manual pause controls.
- Add immutable project-local checkpoint revisions, checksum-chain fallback, and budgeted recovery.
- Add Shader and MonoScript AssetDatabase oracle fixtures without changing `unity_non_code_v1` coverage.
- Add budgeted canonical JSONL snapshot publication with manifest and payload read-back validation.
- Add project-local producer state with an atomic generation pointer switch and crash-window recovery.
- Add opt-in automatic first-build scheduling, checkpoint-first retry, and shallow active-generation startup validation.
- Persist producer `building` and `failed` lifecycle state during scanning, before publication begins.
- Cover every publication commit fault point, active payload tampering, and sequential stale-state writes in the Phase 1 suite.
- Expand the Phase 1 validation report to 72 cases with suite, environment, and per-test timing metadata.
- Add the Phase 2 6A storage-independent in-memory search, get, dependency, and reverse-reference query contract with stable paging and shortest-depth traversal tests.
- Add the Phase 2 6B active published-snapshot reader with manifest-bound query identity, streaming payload validation, and fail-closed protocol/graph tests.
- Add the Phase 2 6C query response envelope, context-bound opaque cursors, producer-state freshness classification, `require_fresh`, and old-generation replacement-build coverage.
- Add the Phase 2 7A .NET SQLite sidecar generation builder with project-local restore/publish scripts, immutable generation staging, atomic consumer state, old-active validation, schema/content/integrity checks, reparse-point rejection, offline restore verification, and win-x64 self-contained runtime validation.
- Add the Phase 2 7B active SQLite read index with 6A query parity, 6C response envelopes and context-bound cursors, conservative default freshness, checkout isolation, and old-generation session pinning during replacement builds.
- Add the Phase 3 8A persistent AssetPostprocessor observation queue with static code filtering, cross-scope move retention, dirty-fence recovery, bounded bulk-reconcile escalation, and pending-aware startup gating.
- Add the Phase 3 8B quiet-window incremental reconciler with authoritative final AssetDatabase facts, deterministic canonical deltas including no-op sequences, complete active-chain reads, CAS producer advancement, and atomic whole-queue acknowledgement.
- Add the Phase 3 8C checkpointed authoritative bulk reconcile, interrupted publication recovery, canonical archived-queue receipts, long-path-safe atomic file operations, and immutable SQLite delta revisions keyed by generation, sequence, and head hash.
- Add the Phase 4 9A official C# SDK stdio server, fixed project binding, parameterless read-only `resdb_status`, no-mutation status validation, deterministic test artifact cleanup, long-path-safe SQLite opening, and online/offline MCP distribution checks.
- Add the Phase 4 9B batch-first `res_search`, `res_get`, `res_dependencies`, and `res_references` tools with one process-level generation manager, one validated SQLite session/connection, one database worker, a 32-call bounded queue, explicit batch/result/time budgets, strict argument shapes, stable errors, set-oriented Get, cancellation, and revision-bound cursors.
- Add the project-local `phase4-9b-v1` capacity acceptance for 100,000 Assets, 500,000 direct edges, 128 concurrent calls, revision-switch validation counts, queue/connection/CPU/working-set metrics, and JSON/Markdown reports under `Library/ResDB/reports`.
- Add the Phase 4 9C Codex project template, a project-local active runtime descriptor and stable launcher, complete self-contained distribution manifests, isolated Codex project/template checks, official SDK launcher calls, online/offline reports, and a provider-isolated `resdb_status` smoke test without user-level MCP registration or credential access.
- Allow restore, publish, distribution verification, runtime installation, and cleanup to target an explicit consumer Unity project while preserving the repository fixture default.
