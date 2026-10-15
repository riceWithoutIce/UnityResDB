# Production Project Runtime v1 Contract

Status: accepted Integration C-4 implementation contract. This contract
connects the reviewed external-source components in one Unity checkout but does
not claim representative-project acceptance or a completed Unity query panel.

## 1. Purpose

The production project runtime connects one Unity checkout to one external
Project Service without moving source parsing, indexing, SQLite writing, or MCP
queries onto the Unity main thread.

The process topology is fixed:

```text
Unity Window -> fixed project-local command slots
                         |
                         v
one Project Service host -> at most one Index Worker child
             |                         |
             |                         v
             |              Stable Reader -> YAML Provider
             |                         -> one Aggregator -> one SQLite writer
             v
one Query Manager -> one read-only SQLite connection
             ^
             |
Codex stdio bridge(s) -> one current-user project pipe
```

The Project Service is the only heavy long-lived process for one checkout.
Stdio bridges are lightweight protocol adapters and never become database or
index owners.

## 2. Runtime distribution

The self-contained .NET 10 `win-x64` distribution is installed below
`Library/ResDB/runtime`. `active-runtime.json` selects one immutable
distribution and binds package version, RID, relative runtime directory,
manifest name, and manifest SHA-256. The manifest binds the entry point and
every distributed file by relative path, length, and SHA-256.

Unity resolves only a contained, non-reparse project-local runtime whose active
pointer, manifest, package version, RID, entry point, entry-point length, and
entry-point hash all validate. The stable PowerShell launcher independently
validates its project binding, active pointer, manifest, required runtime
inventory, and critical file lengths before starting `mcp-bridge`.

The Stable Reader production assembly is always a class library. Its discovery,
fixture, report, options, and CLI validation capabilities belong to a separate
Harness executable.

The YAML Provider production assembly is also always a class library. It owns
the ordinary Provider and production-required document-range v4 runtime.
Provider CLI dispatch, contracts, Golden fixtures and reports, calibration,
measurement, real-sample validation, and historical v1-v3 sessions belong to a
separate Harness executable that references the Runtime. The Runtime never
references the Harness.

Fact Aggregator and Project Service contract runners opt into the Provider
Harness only for validation builds. Their production builds reference only the
Provider Runtime. A production Sidecar build sets
`ResDBProductionRuntime=true`, so Stable Reader, YAML Provider, Fact
Aggregator, and Project Service are embedded as DLL dependencies while both
validation Harnesses are absent. The Project Service contract runner keeps only
its root host executable while embedding the other production projects as
DLLs. This avoids duplicate apphosts, `.deps.json`, and `.runtimeconfig.json`
files without disabling duplicate-output errors.

### 2.1 Workspace-local release layout - 2026-10-08

Status: accepted release/install design. `TASK-072` implements the workspace
publisher, versioned release manifest and standalone packaged installer; its
generated-filesystem acceptance remains distinct from Unity/consumer acceptance.
Existing project-local publication results remain historical evidence, not proof
of this distribution flow.

Build and verify a release once under the development checkout, then install
that same release into each authorized consuming Unity project. Use a relative
workspace root, never a committed machine-specific absolute path.

```text
<workspace>/
  Packages/                         development source
  FixtureProject/                   existing test project
  dist/
    <version>-<release-id>/
      release.json
      package/
        com.rice.unity-resdb/
          package.json
          Editor/
          README.md
          ...                       required package files and their .meta files
      runtime/
        win-x64/
          runtime-manifest.json
          UnityResDB.Sidecar.exe
          ...                       production dependencies, including SQLite
```

- `dist/` contains generated release artifacts and is excluded from source
  control. Each completed release directory is immutable; changed contents get
  a new release identifier. No `latest` duplicate or archive format is required
  for the initial local stage.
- `release.json` binds release identity, Unity Package version, matching Runtime
  version/RID and artifact digests. Reuse the Runtime manifest for its file
  inventory. Exact manifest codec is an implementation-task decision; this
  agreement does not assert that such a manifest already exists.
- The implemented release codec is `release_manifest_schema_version: 1` with
  exact top-level fields `release_id`, `package`, and `runtime`. `package` binds
  exact `name`, `version`, relative `root`, and an ordinally sorted complete
  `files` inventory whose entries are exact `path`, `length`, and lowercase
  `sha256`. `runtime` binds exact `version`, `runtime_identifier`, relative
  `root`, `manifest_file`, and lowercase `manifest_sha256`. Relative paths reject
  roots, empty/dot segments, parent traversal and colon-bearing segments. The
  installer rejects unknown fields, missing/unmanifested files, ordering or
  identity drift, length/hash mismatch and Package/Runtime version disagreement
  before activation.
- The package is a release snapshot, with installation-required files and stable
  `.meta` identities. Source-build projects, validation fixtures, caches,
  temporary output, test logs and consumer-specific configuration are not
  installation requirements and do not enter the release payload. Final file
  inclusion is validated against the actual package/runtime installer needs.
- Local acceptance installs the snapshot through a local UPM package path (or
  a package file when packaging is later introduced), not the changing source
  tree. Runtime installation consumes the validated prebuilt payload, copies it
  into the target's `Library/ResDB/runtime/releases/`, verifies it and activates
  the project-local pointer. Installer/launcher support must be distributable
  with the release; installation must not depend on development checkout paths,
  .NET SDK, build caches or rebuilding the Runtime in the consuming project.
- Consumer databases, queues and runtime logs remain inside that consumer's
  `Library/ResDB`; they are not release artifacts. Installation and upgrade do
  not initiate a Full Rebuild.
- Future Git URL installation pins the UPM package to a tag or commit and uses
  the same package/Runtime release binding. UPM acquisition alone is not Runtime
  installation. Bundled Runtime versus a matching release download remains a
  later distribution decision; no remote publication or downloader is implied.
- Local acceptance covers package install, corresponding Runtime install,
  explicit Initialize, Service readiness, separately authorized indexing or
  recovery, and query. Version-update acceptance checks package/Runtime agreement.
  Existing Fixture source-linked/live incident state is not switched by this
  documentation change.

`Publish.ps1 -ReleaseId <id>` writes only the workspace `dist/` release and its
owned `.codex-artifacts/` build state. The packaged
`Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release>
-ProjectRoot <consumer> -Activate` validates `release.json`, the complete Package
inventory and Runtime manifest before it copies or selects consumer Runtime
bytes. The installer requires PowerShell Core on .NET 10 but does not require the
.NET SDK, a source checkout, restore, or compilation. Publisher output and a
filesystem-only installation do not establish Unity UPM or live Runtime
acceptance.

## 3. Unity lifecycle boundary

Project initialization and the first full index remain explicit Unity Window
actions. Merely installing the package or runtime cannot create configuration,
start the first index, or activate the legacy AssetDatabase producer.

After configuration exists, the Editor supervisor may start the Project
Service only when either:

- one explicit index request is pending; or
- one canonical project/configuration-bound index claim remains; or
- one production profile request or claim is pending; or
- one complete external active generation already exists.

Malformed, noncanonical, foreign, or configuration-drifted claims fail closed
with a visible `Index claim invalid` supervisor state; they do not satisfy the
start gate.

The supervisor polls with bounded project-local file and process-identity reads.
It never scans Assets, waits for service work, opens SQLite, or calls
AssetDatabase. It validates an existing owner by project identity, PID, process
start time, and selected executable path before deciding whether another launch
is allowed.

The service observes the canonical Editor session. Editor close stops an idle
service; a busy service drains its already admitted bounded job, rejects new
index work, publishes success or failure, preserves tail dirtiness, closes the
query broker, and exits. An MCP bridge cannot extend this lifecycle or start the
service.

## 4. Production service host

`UnityResDB.Sidecar service --project-root <root>` enters the reviewed Project
Service runtime. It acquires the one-checkout lease, connects the external
control adapter, creates one Query Manager and four bounded pipe listeners, and
admits at most one index task.

An admitted index request resolves only configured Unity roots, applies the
reviewed excludes, streams a compact source/meta Manifest, and launches the
same verified Sidecar as one `worker --mode production` child. The Worker uses
the Stable Reader, allowlisted Unity YAML Provider, bounded FactBatch channel,
single Aggregator reader, and single SQLite writer. Publication switches an
immutable generation only after the complete result validates. Failure,
cancellation, hard pressure, or a duplicate GUID preserves the previous active
generation.

For Full Rebuild, the unpublished candidate is disposable scratch state under
[Full Rebuild v2, section 5.1](fast-full-rebuild-v2.md#51-disposable-candidate-and-durable-publication---2026-10-13).
It does not promise per-batch durable recovery or checkpoint resume. Candidate
transactional correctness remains mandatory; complete durable generation
materialization precedes active-pointer publication. The 2026-10-13 policy is
accepted design pending implementation/validation and does not silently change
the shared database policy for incremental work or weaken lifecycle/queue data.

If a terminal result was atomically published before acknowledgement completed,
host restart reuses that same result and never starts another Worker. Recovery
requires the deterministic command/job mapping, request/result generation,
Manifest/configuration identity, terminal publication state, and current active
generation to agree. The host durably publishes the matching terminal ack and
status before retiring the claim, so repeated restart is idempotent.

For every admitted external or automatic Index job, the host also maintains one
project-local `resdb-project-service-index-lifecycle-v1` receipt under the Worker
control root. Its canonical, bounded and atomically replaced record carries the
request/claim hash chain (external jobs), service and Worker launch identities,
successful launch count, maximum concurrent Worker count, duplicate-launch
rejection evidence, terminal result schema and hash, published generation when
applicable, acknowledgement hash for external commands, and claim retirement
eligibility. A published Worker result is strictly
`resdb-index-worker-result-v3`; a failure or cancellation before Worker launch uses
the bounded `resdb-project-service-index-terminal-v1` service terminal record.
Receipt stages are monotonic from `request_validated` to
`claimed`, `worker_launched`, and `terminal`; automatic jobs begin at `claimed`
with canonical absence for external command fields. Missing, conflicting, or
noncanonical evidence fails closed and preserves the claim and prior active
generation. Terminal convergence remains ordered as acknowledgement and service
status, terminal receipt, then matching claim retirement.

Full Rebuild admission additionally requires an explicit finite command stop
budget. Its authoritative origin is the durable lifecycle claim time, not the
Editor click or request-file creation time. The Worker handoff binds the same
origin and deadline, and recovery recomputes remaining duration from that
deadline so Service downtime counts. Each process converts the remaining
duration once to its own monotonic clock; process-local ticks never cross the
wire. Performance targets are observations only and do not impose hidden
elapsed limits.

A Cancel request may target a matching unfinished index claim even when Project
Service status is absent or stale. The host validates lifecycle, process ID,
process start, launch ID and heartbeat evidence before adopting the original
job, then delivers cancellation through the existing task/token and Worker
signal path. It never creates a second Worker for cancellation. Terminal result
evidence rejects repeat cancellation and stays on the existing recovery path;
published-but-unclosed work preserves its active generation.

Launch/service failures retain bounded operation code, owned project-relative
path when available, exception type/chain, stack and native/HResult fields.
Diagnostic capture is secondary and cannot replace the initiating error. A
generic historical `Access denied` message does not establish its operation,
path, ACL cause or a source repair.

For a validated active generation, Project Control status projects
`asset_count` from `assets` and `edge_count` from the distinct
`reference_edges` relation rows. The Fast Worker terminal `fact_count` remains
the accepted input-Fact/evidence metric and is not relabelled as a distinct edge
count. Project status and query status therefore compare `edge_count` only for
the same generation; query `evidence_count` is a separate evidence-row unit.
Failure to refresh these diagnostic counters does not change the terminal
result, acknowledgement, lifecycle receipt, active generation, or recovery.
Failed and cancelled terminal paths retain the last accumulated record counters
and phase timing that were already observed. These counters keep their named
units: record counts are not file throughput, byte totals are bytes, and timing
totals are microseconds or schema-bound clock ticks. Nested Provider read/bridge
measurements may overlap their containing execution interval and are not summed
as independent wall time.

After the explicit first full index exists, the host creates at most 16
recursive root Watchers with 16 KiB buffers. Their callbacks retain at most 128
detailed paths and 100,000 events per two-second quiet window. Every host start
queues one `OfflineInterval` full reconcile so changes made while the Service
was stopped converge before freshness is restored. A sealed Watcher batch is
currently widened to a conservative full reconcile; batches observed during a
Worker set only one bounded tail. These internal jobs use independent job IDs
and never create or complete a Unity Window command acknowledgement.

No production scan uses AssetDatabase. All runtime, manifest, staging, index,
lease, control, log, and report files remain below the selected checkout's
`Library/ResDB`.

## 5. MCP and Codex boundary

The Unity Window exposes explicit Configure, Validate, Repair, and Remove
actions for one managed `[mcp_servers.unity_resdb]` block in the checkout's
repository-level `.codex/config.toml`. These actions do not inspect or modify
the user-level Codex configuration, authentication file, provider selection, or
credentials. Conflict outside the exact managed block fails closed.

The installed launcher now selects `mcp-bridge`, not the historical direct
SQLite MCP mode. Each Codex task may own one stdio bridge, while all bridges for
the checkout converge on the one Project Query Manager, bounded 32-call queue,
database worker, and read-only connection.

The five MCP tools remain read-only. They cannot initialize the project, start
the service, create or wake a Worker, reconcile files, build an index, repair a
generation, migrate or compact SQLite, or wait for freshness. `require_fresh`
is a fast precondition.

## 6. Client acceptance preconditions

Production launcher acceptance is intentionally not self-bootstrapping. Before
`ClientAcceptance.ps1` may call the installed bridge, the operator must have:

1. installed and activated the requested online or offline runtime;
2. initialized the project from the Unity Window;
3. completed the explicit first external-source full index; and
4. kept the matching Project Service running.

The acceptance script verifies those records, restores only the project-local
locked toolchain, validates the already active distribution, and calls status
and search through the official MCP SDK. It never publishes over a running
service or creates any lifecycle/index state.

## 7. Required validation and remaining work

The isolated gate covers production scan/publication, startup offline recovery,
Watcher-triggered replacement, broker query, idle Editor-close exit, durable
lease release, online/offline self-contained publication, dependency/native
library/license verification, Unity runtime registration, and ordinary EditMode
regression.

An optional legacy Sidecar import requires a compatible AssetDatabase producer
snapshot. It is not an external-route gate and must not regenerate or activate
that producer to manufacture a pass.

User-driven first-full lifecycle, restart recovery, startup reconciliation,
old-generation readability, automatic maintenance, locked operating budgets,
and representative-project scale remain distinct acceptance surfaces. Concrete
run evidence stays in ignored reports or external acceptance records.
