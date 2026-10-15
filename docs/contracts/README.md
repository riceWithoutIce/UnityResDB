# UnityResDB Contracts

These contracts freeze protocol and query behavior before later storage and MCP implementations.

## Development routing

- [Session Profile Routing v1](session-profile-routing-v1.md)

## Current source-index route

- [External Source Reference Index v1 decision](external-source-reference-index-v1.md)
- [Full Rebuild v1 contract (current implemented coverage semantics)](fast-full-rebuild-v1.md)
- [Full Rebuild v2 Unity-import and meta-coverage contract (design, not activated)](fast-full-rebuild-v2.md)
- [External Source Parser v1 contract](external-source-parser-v1.md)
- [Large Unity YAML Budget v1 contract](large-unity-yaml-budget-v1.md)
- [Unity YAML Document-Range Parallelism v1 rejected contract](unity-yaml-document-range-parallelism-v1.md)
- [Unity YAML Size-Targeted Document-Range Parallelism v2 contract](unity-yaml-document-range-parallelism-v2.md)
- [Unity YAML Isolated Document-Range Parallelism v3 contract](unity-yaml-document-range-parallelism-v3.md)
- [Unity YAML Document-Range v3 four-Parser completion baseline](unity-yaml-document-range-v3-completion-baseline.md)
- [Unity YAML Automatic Document-Range Parallelism v4 contract](unity-yaml-document-range-parallelism-v4.md)
- [Unity YAML Document-Range v4 spill capacity and observability](unity-yaml-document-range-v4-spill-capacity-observability.md)
- [Unity YAML Document-Range v4 profile candidate JSON Schema](unity-yaml-document-range-profile-v4.schema.json)
- [Unity YAML Document-Range v4 Scene profile v2 calibration contract](unity-yaml-document-range-v4-scene-profile-v2-calibration.md)
- [Unity YAML Document-Range v4 Scene profile v2 review](unity-yaml-document-range-v4-scene-profile-v2-review.md)
- [Unity YAML Document-Range v4 Scene profile v3 replacement calibration](unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration.md)
- [Unity YAML Document-Range v4 crossover measurement](unity-yaml-document-range-v4-crossover-measurement.md)
- [Unity YAML Document-Range v4 four-to-five lane measurement](unity-yaml-document-range-v4-four-to-five-lane-measurement.md)
- [Unity YAML Document-Range v4 user settings](unity-yaml-document-range-v4-user-settings.md)
- [Unity YAML Document-Range v4 user settings JSON Schema](unity-yaml-document-range-v4-user-settings.schema.json)
- [Manual Large Scene v1 contract](manual-large-scene-v1.md)
- [Project Service Lifecycle v1 contract](project-service-lifecycle-v1.md)
- [Watcher Aggregation v1 contract](watcher-aggregation-v1.md)
- [Manifest Reconcile v1 contract](manifest-reconcile-v1.md)
- [Index Worker Control v1 contract](index-worker-control-v1.md)
- [Index Worker Attempt Settings Handoff v1 contract](index-worker-attempt-settings-handoff-v1.md)
- [Unity Window Control v1 contract](unity-window-control-v1.md)
- [Development UI Cleanup v1 contract and deferred formal UI TODO](development-ui-cleanup-v1.md)
- [Project Service Control Adapter v1 contract](project-service-control-adapter-v1.md)
- [Project Query Manager v1 contract](project-query-manager-v1.md)
- [Production Project Runtime v1 contract](production-project-runtime-v1.md)
- [Production Execution Profile v1 contract](production-execution-profile-v1.md)
- [Production Execution Profile v1 JSON Schema](production-execution-profile-v1.schema.json)
- [Active Production Execution Profile v1 JSON Schema](production-execution-profile-active-v1.schema.json)
- [Production Execution Profile Activation Command v1 contract](production-execution-profile-activation-command-v1.md)
- [Production Execution Profile Activation Request v1 JSON Schema](production-execution-profile-activation-request-v1.schema.json)
- [Production Execution Profile Activation Ack v1 JSON Schema](production-execution-profile-activation-ack-v1.schema.json)
- [Unity Query Test Client v1 contract](unity-query-test-client-v1.md)
- [Representative Project Entry v1 contract](representative-project-entry-v1.md)
- [Representative Project Entry v1 JSON Schema](representative-project-entry-v1.schema.json)
- [Representative Dataset Manifest v1 contract](representative-dataset-manifest-v1.md)
- [Representative Dataset Manifest v1 JSON Schema](representative-dataset-manifest-v1.schema.json)
- [Representative Capture Observability v1 contract](representative-capture-observability-v1.md)
- [Representative Capture Status v1 JSON Schema](representative-capture-status-v1.schema.json)
- [Representative Capture Result v1 JSON Schema](representative-capture-result-v1.schema.json)
- [Rebuild Projection Gate v1 contract](rebuild-projection-gate-v1.md)
- [User-facing Safety and Tools v1 contract](user-facing-safety-and-tools-v1.md)

The 2026-07-25 decision replaces the AssetDatabase producer as the primary v1
fact source. Earlier producer and Phase 5 documents remain historical evidence;
where they conflict with the source-index decision, the source-index decision
controls.

## Phase 0 protocol

- [Project identity and resource coverage](project-identity-and-coverage.md)
- [Producer activation, resource, and retention boundary](producer-runtime-boundary.md)
- [UnityResDB settings JSON Schema](unity-resdb-settings.schema.json)
- [Snapshot, delta, generation, and index state protocol](snapshot-delta-protocol.md)
- [Protocol JSON Schema](resdb-protocol.schema.json)
- [Protocol examples](examples)

## Phase 2 query POC

- [In-memory read query contract](read-query-contract.md)
- [Active published snapshot reader contract](published-snapshot-reader-contract.md)
- [Query response envelope, cursor, and freshness contract](query-response-envelope-contract.md)

## Phase 3 incremental producer

- [Persistent change observation queue contract](change-queue-contract.md)
- [Change observation batch JSON Schema](change-queue.schema.json)
- [Incremental reconcile and delta publication contract](incremental-reconcile-contract.md)
- [Bulk recovery and SQLite convergence contract](bulk-recovery-and-convergence-contract.md)

## Phase 4 stdio MCP

- [Stdio MCP status contract](stdio-mcp-status-contract.md)
- [Stdio MCP query, batching, and capacity contract](stdio-mcp-query-contract.md)
- [Project client launch and self-contained distribution contract](project-client-launch-contract.md)

## Phase 5 large-project acceptance

- [Large-project build and query concurrency contract](large-project-build-and-query-concurrency-contract.md)
- [External Source Worker representative-project entry contract](representative-project-entry-v1.md)
- [Representative-project private dataset manifest contract](representative-dataset-manifest-v1.md)
- [Representative-project capture observability contract](representative-capture-observability-v1.md)

Machine-checkable protocol schemas and examples are stored beside these documents.
