# Unity ResDB Project Service POC

This test-only `.NET 10 win-x64` POC implements independently reviewable slices
of Project #20. It freezes Project Service bootstrap, lifecycle, ownership, and
Index Worker dispatch boundaries, then adds bounded Watcher dirty hints and
quiet-window aggregation plus a dependency-free streamed Manifest Reconcile
model. Its final Integration B slice launches one real external Worker process
and connects the reviewed Stable Reader, Unity YAML Provider, single-writer
Fact Aggregator, SQLite staging, and immutable generation publisher.
Integration C-2 adds a test-only adapter for the Unity Window's three fixed
command slots, canonical Editor session observation, recoverable claim/ack,
manual lifecycle control, and bounded service status publication.
Integration C-3 adds one project Query Manager with a bounded 32-call queue,
one database worker and one validated read-only SQLite connection, plus a
current-user named-pipe broker shared by lightweight Codex stdio bridges.
Integration C-4 adds the production Sidecar host, external Manifest scan,
verified Worker dispatch, hosted Query Manager/broker, Unity Editor supervisor,
and project launcher selection while retaining the explicit first-full gate.
The production host now owns the reviewed bounded root Watchers, performs one
offline-interval full reconcile after each start, widens Watcher batches to a
correctness-first full reconcile, and coalesces changes during a Worker into
one bounded follow-up tail.

Acceptance B Stage 4A adds three offline commands. The content-reading
`representative-prepare-manifest` command captures one explicitly selected
root/exclude scope into a private, project-local dataset. It uses the production
scanner, bounded external sorting, one active source stream, strong Windows
file identities, pre/post inventory equality, final identity revalidation, and
same-volume atomic publication. It never starts Unity, a Service, a Worker, or
a Parser, and it never emits paths, hashes, or dataset identity on the console.

The non-source-reading `representative-compose-entry` command verifies one
locked dataset, reads the project-local production configuration and parallel
settings plus the active package-registered production execution profile, and
joins them with a strict reviewed composition request. It derives the sanitized
Provider/routing/lane projection, locked-versus-observed profile hashes, exact
resource arithmetic, and freshness expiry, then atomically publishes a new
`entry.json`.
It does not inspect `Assets` or `Packages`, infer database size or safety,
create authorization, change a Worker limit, run preflight, or start Stage 4.

The package-owned execution-profile registry retains the unchanged
`acceptance_pending/v1` bootstrap tuple and the opt-in
`development_validation/v1` tuple. The latter raises only cumulative input to
128 GiB, candidate database to 8 GiB, build target to 30 minutes, and hard
elapsed time to 2 hours; the 4 GiB single-source and 2 GiB Working Set limits
remain unchanged. A missing active binding always selects the bootstrap tuple
at epoch zero. Registration does not activate the development tuple, and this
slice now exposes one project-bound Project Service request/claim/ack channel
with active-tuple compare-and-swap, atomic profile-store reuse, terminal
rejection, and binding-before-ack crash recovery. Project Control exposes the
sole producer as a default-collapsed advanced selection with capacity
confirmation and a create-new request write; it observes but never mutates the
Service-owned active binding. A valid request or claim can start the Editor
Supervisor before first-full completion, while invalid or foreign activation
state fails closed before launch. CLI and MCP still expose no activation
surface. See
[Production Execution Profile v1](../../../../docs/contracts/production-execution-profile-v1.md)
and [Production Execution Profile Activation Command v1](../../../../docs/contracts/production-execution-profile-activation-command-v1.md).

The non-content-reading `representative-preflight` command consumes one already
prepared, sanitized evidence JSON, validates the locked external-Worker entry
boundary, and writes one atomic result below
`Library/ResDB/reports/representative-project-entry-v1/`. It does not enumerate
project resources, read a Scene, start Unity, launch a Worker, or grant canary
authority. The target range drives automatic lane estimates; four lanes are a
comparison baseline while 32 remains the non-configurable engine limit.

The contract requires visible Unity Window authority for project initialization,
the first full index, and production profile selection. Editor-open automatic
start is allowed only after a complete active index exists; an explicit valid
index or profile-activation request is a separate bounded launch reason. MCP
observations cannot start the service, submit index work, select a profile, wait
for a worker, or create a lease.

One checkout owns one exclusive service lease. Its persisted owner descriptor
binds project and instance identity to PID, process start time, a launch ID, and
a monotonic heartbeat. PID reuse alone cannot prove ownership. A second owner
fails closed while the lease is held; an active descriptor can be recovered as
stale only after the operating-system lease is absent.

The lifecycle kernel permits at most one active Index Worker. Changes arriving
during a job collapse into one bounded tail marker regardless of event count.
Editor close stops an idle service immediately; a busy service enters draining,
rejects new jobs, completes or fails the current job, preserves tail dirtiness,
and exits.

On Windows, one fixed-buffer recursive `FileSystemWatcher` is created per
non-overlapping configured root, never per directory or file. Callbacks only map
paths and update a bounded in-memory accumulator. Source and `.meta` hints pair
to one resource key; repeated create/change/delete/rename hints collapse into
operation flags. Detailed-path capacity, event rate, overflow, directory hints,
Watcher errors, and invalid paths promote to sticky `bulk_dirty`, discard all
path details, and retain only bounded reasons plus stability time.

Manifest candidates store one compact logical record per resource with separate
source and `.meta` fingerprints. Fixed-size JSONL chunks and fixed-fan-in merge
passes provide path and GUID indexes without a giant array or GUID hash set.
Targeted paths preserve unselected records, subtree selectors stream prefix
replacement, and full selection handles offline/bulk/scope recovery. The diff
keeps deletion, missing/orphan meta, move, same-path GUID replacement, Package
replacement, and removal-from-scope meanings distinct.

The Worker consumes one strict canonical request bound to a complete Manifest
receipt and exact source roots. It emits project-local PID/start-identity
heartbeats and one terminal result. One launch lock plus one child-held Worker
lock prevent concurrent workers. Parser tasks share a bounded Aggregator queue,
one Aggregator reader, and one SQLite writer connection. Cancellation, hard
pressure, receipt mismatch, and invalid source bindings preserve the previous
active generation; accurately marked abandoned staging is recovered without
deleting unmarked or immutable generation directories.

Each Unity YAML attempt can carry one linked deadline. Staging schema
`external-fact-staging-v5` retains its attempt class, elapsed time, bytes read,
diagnostics, provisional counts, committed Fact count, and failure details;
timed-out attempts commit zero Facts. The production default requires
`valid_complete`, so every source or `.meta` Provider failure preserves the
active generation. This path does not filter, split, rewrite, or modify large
source assets. Any degraded-publication or coverage-filter policy requires a
separate generic, versioned configuration and is not bundled as a consumer
preset.

Validation harness storage is resolved in this order: an explicit
`-ValidationRoot`, `UNITY_RESDB_VALIDATION_ROOT`, then the repository-local
`.codex-artifacts/unityresdb-validation` default. The operating-system
temporary directory is never an implicit validation root. Each invocation owns
one run directory while package and HTTP caches are shared:

```text
<validation-root>/cache/
<validation-root>/runs/<suite>/<run-id>/
<validation-root>/evidence/<suite>/<run-id>/result.json
```

Run the bounded contract harness from the repository root:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1'
```

The runner performs one locked restore, one no-restore build, and the selected
contract command inside the same owned run. A `finally` boundary publishes a
bounded canonical result and removes build, publish, temporary, synthetic
dataset, and detailed record files. Cache provisioning is serialized, and the
cache becomes reusable only after the locked restore and lock-digest checks
succeed. `Clean.ps1` accepts one exact suite/run identity and reclaims it only
when strict ownership and dead-process checks succeed; it never scans or
removes an arbitrary parent directory.

After publishing the POC runtime, prepare a private dataset only after the
selected content-read scope has been reviewed and authorized:

```powershell
& dotnet '<project-service-runtime.dll>' representative-prepare-manifest `
  --project-root '<unity-project-root>' `
  --output '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<capture>\dataset' `
  --root 'Assets' `
  --exclude 'Assets/Generated'
```

Repeat `--root` and `--exclude` as needed. Roots must be non-overlapping and the
final `dataset` directory must not exist. Exit `0` means exactly `manifest.json`
and `records-by-path.jsonl` were atomically published; exit `1` means no
trustworthy final capture was published. Detailed records and all descriptor
identities remain private local evidence. Deterministic `.meta` content errors
are retained as `invalid_meta` rows with stable failure codes and do not stop
the capture; structural, stability, safety, and cancellation failures still do.

Compose an entry only after the independent observations in the strict request
have been reviewed. The dataset, request, and new entry must share one direct
capture directory:

```powershell
& dotnet '<project-service-runtime.dll>' representative-compose-entry `
  --project-root '<unity-project-root>' `
  --dataset '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<capture>\dataset' `
  --request '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<capture>\composition-request.json' `
  --entry '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<capture>\entry.json'
```

Exit `0` means an entry was published; exit `1` means no trustworthy entry was
published. Composition success is not a readiness decision. Locked/observed
drift, a lane estimate above 32, active-profile input capacity, resource pressure,
or incomplete authorization remain visible to preflight. The command does not
overwrite an existing entry or print private identities and totals.

Invoke preflight only with project-local evidence and result paths:

```powershell
& dotnet '<project-service-runtime.dll>' representative-preflight `
  --project-root '<unity-project-root>' `
  --evidence '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<entry>\entry.json' `
  --report '<unity-project-root>\Library\ResDB\reports\representative-project-entry-v1\<entry>\result.json'
```

Exit `0` means entry-ready, exit `2` means a fail-closed result was written,
and exit `1` means no trustworthy result could be established. None of these
codes starts the canary. A real representative-source read and full build still
require separately recorded, single-run authorization.

The contract suite does not start Unity or activate production maintenance.
C-4 hosts the production Service only against a synthetic Unity
project created below the project-local POC workspace; it proves external scan,
publication, startup recovery, Watcher-triggered replacement, broker query,
Editor-close exit, and lease release without modifying Unity resources. The
file control adapter writes only its fixed project-local control records. One
disposable Windows Watcher smoke and all Manifest, Worker, SQLite, generation,
and report files remain below `Library/ResDB`.
