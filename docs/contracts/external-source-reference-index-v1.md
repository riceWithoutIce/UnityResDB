# External Source Reference Index v1 Decision

Status: accepted architecture baseline. The Provider-to-Aggregator gate and
Project Service/Worker Integration B gate are approved.
Parser semantics, selection gates, and acceptance are frozen in
`external-source-parser-v1.md`; final Parser selection and numeric resource
limits remain evidence-gated. Production activation and acceptance remain
gated by later Unity Window, repository-fixture, and representative-project
acceptance.

This decision supersedes the AssetDatabase producer and large-project route
selection in `docs/ROADMAP.md` and
`large-project-build-and-query-concurrency-contract.md`. Those documents remain
historical evidence for the rejected route. Existing SQLite query, MCP,
project-isolation, batching, and bounded-resource work may be reused only when
it complies with this decision.

## 1. Decision level

This document separates decisions so later Parser work cannot silently change
the product contract:

- **Frozen** means explicitly aligned and required for v1.
- **Recommended v1** means accepted as the first implementation and may be
  tuned from measured time, memory, CPU, or disk evidence without changing
  query semantics.
- **Pending** means discussion is still required before implementation.

## 2. Product and correctness boundary

### 2.1 Frozen

- The primary fact source is external, read-only parsing of Unity `.meta` and
  allowlisted Unity YAML files. Full and incremental indexing do not call
  `AssetDatabase` or wait for the Unity main thread.
- ResDB is a source-visible reference graph. It does not claim parity with
  `AssetDatabase.GetDependencies` or complete Unity importer/runtime semantics.
- Correctness means 100% coverage of the explicitly declared source formats,
  roots, fields, and relation types. Unsupported, opaque, missing, excluded,
  and failed inputs must remain observable.
- Shader-to-Material, MonoScript-to-Prefab, Material-to-Prefab,
  Texture-to-Material, and Texture-to-Prefab reverse-reference workflows are
  required. The stored graph uses the canonical source-to-dependency direction;
  the named workflows use the reverse `References` query.
- Shader includes and other code relationships belong to CodeDB and are not
  part of ResDB v1.

### 2.2 Canonical graph direction

Examples of stored edges are:

```text
Material -> Shader
Material -> Texture
Prefab   -> Material
Prefab   -> Texture
Prefab   -> MonoScript
Scene    -> Prefab / Material / Texture / MonoScript
```

`Dependencies` follows these outgoing edges. `References` traverses them in
reverse and answers which resources reference the selected target.

## 3. Process and ownership model

### 3.1 Frozen

- One checkout has one project identity and one heavy Project Service.
- One checkout has at most one Index Worker at a time. A file, resource, AI
  request, MCP tool, or Codex session must never create another Index Worker.
- Parser concurrency is a bounded thread pool inside the Index Worker, not a
  process per file.
- The Project Service owns lifecycle, change aggregation, scheduling, writer
  serialization, validation, active revision selection, and query dispatch.
- The Index Worker reads sources and writes only its assigned staging root. It
  cannot expose MCP, select the active database, modify configuration, or write
  source files.
- MCP tools share one project Query Manager, one bounded global queue, and a
  bounded database execution model. Tools and batch members do not own database
  connections or worker processes.

### 3.2 MCP transport boundary

Codex may require a lightweight stdio transport process per client session.
Such a bridge may only forward requests to the project service. It must not
open or validate the database, scan files, cache generations, or execute
queries itself. A project-local multi-client IPC transport, such as a Windows
named pipe derived from `instance_id`, is the current recommended design.

The exact IPC implementation remains pending a separate transport review. It
must not introduce a machine-global daemon or an externally reachable network
listener.

## 4. Initialization and lifecycle

### 4.1 Frozen explicit bootstrap

- `Initialize Project` is a visible Unity Window operation.
- `Configure MCP` is a separate visible Unity Window operation and may modify
  only the reviewed project-local MCP configuration block.
- The first full index is started only by an explicit Unity Window action.
- Initialization, MCP connection, project open, and an MCP query cannot trigger
  the first full index.
- A failed or cancelled initial build does not enable automatic maintenance.

### 4.2 Frozen steady-state lifecycle

After project initialization and the first complete active index:

- the Project Service may follow the Editor project session and start when the
  Editor opens;
- routine source changes may trigger automatic bounded maintenance under the
  configured policy;
- an idle Project Service exits after the Editor closes;
- a busy Project Service enters draining, rejects new index work, completes or
  fails the current bounded job, commits atomically or rolls back, records any
  later changes as dirty, and then exits; and
- Editor crash recovery uses a project-bound PID, process start identity, and
  heartbeat rather than trusting a PID alone.

Every job retains its own cancellation, resource, and liveness limits. Draining
cannot turn a stuck worker into an immortal process.

Whether an existing MCP client lease may extend Project Service lifetime after
the Editor closes remains pending. The current recommendation is to drain and
exit with the Editor session.

## 5. Read and write capability separation

### 5.1 Frozen MCP read semantics

MCP exposes read-only status, Search, Get, Dependencies, and References. It:

- reads only a validated database revision and persisted index/service state;
- does not create, migrate, repair, refresh, reconcile, rebuild, or compact a
  database;
- does not read YAML, `.meta`, Assets, Package sources, or Editor state as a
  query fallback;
- returns `not_found`, `index_not_initialized`, schema/corruption errors, or a
  freshness error rather than attempting repair;
- returns only indexed content and explicit coverage metadata; and
- never waits for or triggers a newer revision. `require_fresh=true` fails
  quickly when its requirement is not met.

The MCP query capability must not reference or receive an index-control API.
The Window control capability and MCP query capability use separate command
surfaces.

### 5.2 Frozen automatic write authority

Only bootstrap writes are required to be visible user actions. After the first
complete index, the Project Service may automatically maintain derived index
state below `Library/ResDB` in response to an accepted change policy.

Automatic maintenance may handle:

- bounded file-change batches;
- startup reconciliation after an offline interval;
- Git/SVN event storms after a stable window;
- Watcher overflow;
- directory moves or deletions; and
- a single coalesced tail batch created while another job is active.

Missing databases, schema or coverage upgrades, configuration changes,
identity mismatch, and database corruption do not trigger an automatic full
rebuild. They stop automatic maintenance and require a visible Window action.

### 5.3 Recommended v1 database writes

- Initial, manual full, schema replacement, and large bulk jobs build a new
  SQLite database in staging, validate it, and atomically select it.
- Routine incrementals parse outside the database transaction, then apply one
  complete `ChangeBatch` through one SQLite WAL transaction and increment the
  logical revision once.
- Queries see the prior committed revision until the transaction commits.
- A failed transaction rolls back, preserves the prior revision, keeps the
  change pending, and exposes `dirty_failed` without infinite retries.
- Bounded cursor snapshot leases preserve pagination across a revision change.
- Revision count, WAL/database growth, and Editor idle state jointly trigger a
  bounded compaction into a replacement generation.

Numeric transaction, WAL, lease, and compaction thresholds remain pending POC
evidence.

## 6. Batch-first MCP behavior

### 6.1 Frozen

- Multiple known assets for the same operation are submitted through one MCP
  call containing an array.
- Multiple search terms are submitted through one Search batch.
- Multiple Get, Dependencies, or References requests are submitted through one
  corresponding tool batch.
- Server execution must also be batched. One API call cannot open one database
  operation or connection per resource internally.
- Compatible concurrent requests from multiple sessions may be coalesced by
  the Project Service within a bounded short window.
- Only a data dependency where one result determines the next request justifies
  another MCP round trip.

Batch sizes, return limits, cursor lease counts, fairness quotas, and whether a
heterogeneous `res_batch` tool is needed remain pending.

## 7. Watcher, aggregation, and reconciliation

### 7.1 Frozen Watcher role

- On Windows, use a bounded number of recursive root watchers, not one watcher
  per file or directory.
- File events are dirty hints, not an authoritative history.
- Callbacks do not read, hash, parse, or write SQLite. They only normalize and
  enqueue bounded event metadata.
- Paths are deduplicated and source files are paired with their `.meta` files.
- Repeated create/change/delete/rename events collapse into one logical intent.
- Queue capacity, event-rate threshold, directory-level changes, and Watcher
  overflow promote the state to `bulk_dirty`.
- In `bulk_dirty`, detailed paths are discarded and later events update only
  the stability time. Memory cannot grow with the number of events.

Deep directory trees do not create per-directory watchers on the supported
Windows path, but longer relative paths consume more event-buffer space.
Overflow is expected and recoverable because it always triggers reconciliation.

### 7.2 Frozen reconcile selection

- A small stable path set uses targeted reconciliation.
- A new directory may use subtree reconciliation.
- A deleted directory streams old Manifest records by normalized path prefix.
- Startup after an offline interval, Watcher overflow, or an unbounded Git/SVN
  change uses full reconciliation.
- Git/SVN adapters may provide read-only batch hints, but they are never the
  correctness source and may not modify VCS metadata or install hooks.
- Changes that arrive during a job are coalesced into one bounded tail batch.
  The service cannot incorrectly report `fresh` while pending work remains.

### 7.3 Manifest boundary

- The Manifest has one compact logical record per resource, including separate
  source and `.meta` fingerprints where needed.
- It is stored and merged through streaming database cursors or equivalent
  bounded records. It is not a giant JSON array or an in-memory object graph.
- Binary contents that cannot produce source-visible outgoing references are
  not repeatedly hashed merely to emulate importer semantics outside the v1
  contract.

## 8. Delete, move, and identity semantics

### 8.1 Frozen

- Asset and `.meta` deletion events are paired and reconciled against final
  disk state after a stability window.
- Missing asset plus missing `.meta` deletes the source node and its outgoing
  edges in the next committed revision.
- Missing asset with remaining `.meta` is `orphan_meta`.
- Existing asset without `.meta` is `missing_meta` and cannot become a normal
  indexed node.
- Old path disappearance and new path appearance with the same GUID is a move.
- The same path with a new GUID is old identity deletion plus new identity
  creation.
- Incoming edges from surviving sources are not discarded when their target is
  deleted. A referenced deleted GUID remains a `missing_target` so broken
  references stay queryable.
- A directory deletion is one streamed/bulk database operation, not one worker
  or transaction per resource.

## 9. Scope, Packages, and exclusions

### 9.1 Frozen roots

- The default logical root is `Assets`.
- Additional roots must be valid Unity logical paths under `Assets/...` or
  `Packages/<package-name>/...`.
- Absolute paths, traversal, arbitrary external folders, and project-external
  local packages are rejected.
- A normal resource folder named `Library` is not excluded by name. Only the
  project-root generated `Library` boundary is special.

### 9.2 Frozen Package support

- Embedded packages are supported.
- Local packages whose physical source remains inside the current project are
  supported.
- Registry packages are supported only after explicit user selection.
- Registry resolution reads `manifest.json`, `packages-lock.json`, and the
  selected `package.json` without modifying them.
- Only the active resolved version is scanned. Stale sibling versions in
  `Library/PackageCache` are ignored.
- Indexed paths remain logical `Packages/<name>/...` paths and never expose a
  physical PackageCache version path.
- A missing cache reports `package_unavailable`; ResDB does not download,
  restore, or invoke Unity Package Manager.
- A resolved package version change is one package replacement reconcile.

### 9.3 Frozen exclusion policy

- YAML parsing is selected by a versioned extension allowlist.
- User exclusions support bounded project-relative path prefixes and exactly one
  recursive directory form, `**/<directory-name>/**`. The recursive form matches
  complete normalized path segments at any depth below configured roots; it does
  not match substrings or ordinary filenames containing the directory name.
- Absolute exclusion rules are rejected.
- `AIWork` is excluded only when the authoritative settings explicitly carry
  `**/AIWork/**`; there is no implicit global directory-name ban.
- Settings, formal binding/configuration hashes, Inventory, source/body routes,
  import callbacks and queue scope preserve the same ordered rule values.
- Broad name rules such as `**/Library/**` are forbidden because legitimate
  shader, code, or resource libraries may use that folder name.

## 10. Nodes and source-format coverage

### 10.1 Frozen

- The first YAML allowlist includes `.prefab`, `.unity`, `.mat`, `.asset`,
  `.anim`, `.controller`, and other explicitly versioned Unity native asset
  extensions. ScriptableObject data normally enters through `.asset`.
- Remaining native-extension entries are evidence-gated by
  `external-source-parser-v1.md`; each addition requires reviewed fixtures and
  an explicit versioned registry entry.
- `.cs` and `.shader` read only their `.meta` identity. They are searchable
  reference targets, accept incoming edges, do not read source contents, and
  do not produce outgoing edges.
- Binary resources such as PNG, FBX, and Audio are searchable `opaque` nodes
  when they have an accepted `.meta` identity. Incoming references can still
  be complete. Outgoing coverage is `meta_only` when a supported `.meta`
  relation exists and otherwise remains opaque.
- Folders and folder `.meta` files are not graph nodes.
- A resource without `.meta` is not indexed as a normal node, but produces a
  visible `missing_meta` coverage diagnostic.
- A valid target GUID without an indexed target remains observable as a
  missing, excluded, package-unavailable, or built-in target according to the
  known evidence.

## 11. Structured reference contract

### 11.1 Frozen object references

- Both inline and block YAML mappings are required:

  ```yaml
  m_Shader: {fileID: 4800000, guid: abcdef..., type: 3}
  ```

  ```yaml
  m_Shader:
    fileID: 4800000
    guid: abcdef...
    type: 3
  ```

- A valid nonzero GUID is required for a cross-resource edge.
- A local `fileID` reference without GUID is intentionally excluded from v1 and
  counted as `local_reference_ignored`, not as missing.
- `fileID` and serialized `type` are retained in evidence. GUID-level graph
  edges remain deduplicated independently from multiple evidence occurrences.
- Arbitrary strings that contain `guid:` or a 32-character value are not
  references. Recognition is structural and context aware.

### 11.2 Frozen relation types

```text
material_shader
component_script
prefab_source
meta_external_object
serialized_reference
```

Special relations are classified from the source document and field context,
not inferred solely from a target extension. Other structured cross-resource
object references use `serialized_reference`; their field path remains in
evidence rather than creating an unbounded relation taxonomy.

### 11.3 Frozen reference states

- `null_reference`: zero fileID with no valid GUID; no graph edge.
- `external_builtin`: a known Unity built-in identity; not a normal project
  resource node.
- `missing_target`: valid GUID with no matching accepted `.meta` identity.
- `excluded_target`: identity exists but is removed by configured scope.
- `invalid_guid`: malformed identity and a parse/input error, not missing.
- Any duplicate active GUID across accepted roots fails the complete candidate
  generation. ResDB never chooses one duplicate automatically.

## 12. `.meta` contract

### 12.1 Frozen v1 fields

- The root `guid` establishes source identity.
- `externalObjects[*].second` produces `meta_external_object` edges.
- `externalObjects[*].first` type, assembly, and name are retained as evidence.
- `.meta` GUID-looking values outside the reviewed field allowlist are not
  treated as edges.
- `defaultReferences` and other importer-specific reference-like fields are
  excluded from v1 until they receive a separate semantic contract.

For an opaque FBX with a Material remap, v1 may produce `FBX -> Material` from
`.meta` while still reporting that binary outgoing coverage is only
`meta_only`.

## 13. Edge and evidence model

### 13.1 Frozen

The graph edge is asset-level and deduplicated:

```text
source_guid
target_guid
relation_type
```

One edge may have multiple evidence records containing:

```text
target_file_id
serialized_type
source_path
source_document_id
field_path
source_line
provider
```

This preserves future sub-asset investigation without multiplying graph paths
when one source references the same target repeatedly.

## 14. Completeness model

### 14.1 Frozen levels

- File-level coverage records stable read, parse result, provider, opaque or
  unsupported state, and failure reason.
- Provider-level coverage records whether every eligible input for that
  provider and scope was processed.
- Generation-level coverage requires all mandatory providers to finish, stable
  source epoch, valid identities, and no duplicate GUID.
- Query-level `analysisComplete` is computed from the sources capable of
  affecting that query. It is not a copy of one global flag.

Examples:

- Forward Dependencies for a successfully parsed Material may be complete even
  when an unrelated Prefab failed.
- Reverse References for a Texture require every in-scope source provider that
  could reference that Texture to be complete for the selected query scope.
- Search completeness depends on identity enumeration.
- References to an opaque Texture can be complete, while that Texture's own
  Dependencies remains opaque or `meta_only`.

Responses expose the query-level boolean plus generation, scope, required and
incomplete providers, and explicit reasons.

## 15. Filesystem safety boundary

### 15.1 Frozen protected paths

Automatic services and workers never modify:

- `Assets/**` or any `.meta`;
- Package manifests, locks, sources, or caches;
- unrelated `ProjectSettings/**`;
- `.git/**`, `.svn/**`, hooks, ignore files, attributes, or work-copy metadata;
- Package source code or business files; or
- paths outside the current project root.

The only reviewed explicit bootstrap exceptions are the Window actions that
write the ResDB project configuration and the project-local Codex MCP block.
All runtime-derived data, locks, journals, databases, reports, caches, and
temporary files remain below `Library/ResDB`.

Before any generated deletion, move, or cleanup, the service verifies the
normalized path, project and job identity, containment, and reparse-point
boundary. It uses no wildcard deletion and fails closed rather than widening a
target path.

## 16. Unity Window boundary

### 16.1 Frozen capability

The Window is an optional visible control and diagnostics client. It does not
scan, parse, build, or query Assets on the Unity main thread. Planned surfaces
are:

- Setup: initialize project identity, roots, exclusions, providers, and limits;
- MCP: install, validate, repair, and remove only the project-local config;
- Index: initial full, manual full, manual incremental, pause, resume, cancel;
- Status: revision, freshness, counts, coverage, errors, timings, CPU, memory,
  and disk;
- Query: bounded Search/Get/Dependencies/References tests with time, depth,
  results, and completeness; and
- Diagnostics: reports, logs, and unsupported/failed input lists.

Window commands enqueue bounded external work and return immediately. They do
not wait synchronously for completion.

## 17. Measurement and rollback boundary

### 17.1 Frozen reports

The v1 POC reports, per provider and total:

- candidates, parsed, opaque, unsupported, missing, excluded, and failed files;
- nodes, deduplicated edges, and evidence occurrences;
- elapsed time, throughput, CPU time, peak and drained memory, and disk I/O;
- largest file, line, scalar, document count, and reference count observed;
- queue high-water, Parser concurrency, retries, changed-during-read cases, and
  resource-limit refusals; and
- SQLite size, WAL growth, transaction time, query latency, and compaction
  behavior.

Concurrency, batch size, quiet window, queue limits, cursor leases, and compact
thresholds may be tuned from evidence without changing coverage semantics.

Changing supported formats, package scope, relation types, evidence retention,
`.meta` fields, reference-state meaning, or completeness rules requires a new
coverage/schema version and a full rebuild. Old and new semantics cannot be
mixed in one active index.

## 18. Accepted Parser contract

The Parser architecture, syntax, Provider layering, stable-read behavior,
streaming output, failure semantics, anomaly handling, implementation-selection
gate, and test/acceptance method are frozen in
`external-source-parser-v1.md`.

The first limited POC uses YamlDotNet as the managed baseline. A strict Unity
streaming Parser is an evidence-triggered challenger rather than a mandatory
first implementation. Production retains exactly one Parser engine and has no
runtime fallback between engines.

Exact numeric budgets, remaining reviewed Unity YAML extensions, and the final
implementation selection require the bounded discovery and locked acceptance
process. Those evidence-gated values cannot widen source scope, reduce facts,
or change graph semantics.
