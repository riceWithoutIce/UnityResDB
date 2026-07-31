# Large-Project Build and Query Concurrency Contract

> **Superseded route outcome:** the product no longer accepts a
> per-Asset AssetDatabase full-build path, regardless of further consumer timing
> measurement. The selected v1 direction is the externally parsed,
> source-visible reference graph defined by
> [External Source Reference Index v1 Decision](external-source-reference-index-v1.md).
> This contract remains historical evidence for why the old producer was
> stopped and for MCP non-blocking requirements that the new route retains.

Status: accepted Phase 5 measurement and route-selection contract. It does not
approve continuous large-project production or select a final
large-project build route by itself.

This contract defines how UnityResDB decides whether its current authoritative
Unity producer remains viable for a project with at least 100,000 eligible
Assets. It also defines the non-blocking boundary between Unity Editor work and
the project-scoped read-only MCP process.

## 1. Evidence boundary

The ordinary package suite is a correctness and safety gate. The explicit
100,000-Asset/500,000-edge capacity fixture is a synthetic memory and structural
bound. Neither result measures real `AssetDatabase` cost, Editor responsiveness,
end-to-end generation readiness, or Unity/MCP resource contention.

Only a representative real-project run may select the production route. Until
that run is accepted, continuous large-project production remains inactive and
the current producer is not
approved for continuous large-project use.

## 2. End-to-end build clock

The five-minute threshold is 300 seconds of end-to-end wall time. The clock
starts immediately before candidate enumeration and stops only after all of the
following are complete:

1. candidate enumeration and coverage filtering;
2. authoritative Unity fact capture;
3. snapshot staging, validation, and immutable publication;
4. SQLite generation build, validation, and active consumer switch; and
5. a bounded read session can open the selected generation and complete its
   first status/query readiness check.

Reports must include each stage separately so a fast Unity scan cannot hide a
slow publisher or SQLite build. Cold and warm observations must be identified;
they must not be combined into one percentile set.

## 3. Route decision

| Observed result | Decision |
| --- | --- |
| End-to-end build is at most 300 seconds and stays inside all resource limits | Route A may be used for an explicit foreground initial build or manual full rebuild. Blocking is accepted only for that explicitly requested operation. |
| End-to-end build exceeds 300 seconds, but quiet cooperative capture preserves the accepted Editor responsiveness boundary | Route B is required. Unity captures bounded authoritative facts while background work performs sorting, deduplication, staging I/O, merge, hashing, serialization, checkpoint maintenance, and SQLite construction. Total convergence may exceed 300 seconds. |
| End-to-end build exceeds 300 seconds and cooperative capture still prevents normal Editor work | Reject the current per-Asset `AssetDatabase` full-build route. Stop before continuous production and screen alternate fact-production routes. |

An automatic startup, AssetPostprocessor callback, Git/SVN bulk observation, or
MCP query must never select the blocking Route A mode. Route A requires an
explicit user action, visible progress, cancellation, and resumable state.
Routine maintenance uses the quiet path.

If one non-preemptible Unity API call is itself responsible for unacceptable
stalls, reducing the per-update operation count is not evidence that Route B
passes. The call-duration distribution and worst observed call must be reported.

## 4. Alternate-route boundary

An alternate route is a new architecture decision, not an implementation
detail:

- Parsing raw YAML, `.meta`, or business files changes the current
  `AssetDatabase`-oracle correctness contract. It is rejected unless a reviewed
  coverage model proves importer, binary Asset, prefab variant, sub-asset, and
  serialized-reference behavior for the declared scope.
- A second or headless Unity process preserves Unity semantics but must first
  pass project-lock, checkout storage, startup time, peak memory, and machine
  contention gates. It is rejected for local use when it reproduces the
  previously observed large-project memory pressure.
- Unity Search/Index Manager remains an optional candidate accelerator, not an
  authoritative dependency, until a separate reviewed POC proves exact direct
  edge coverage and project isolation.

No alternate route may write derived data outside the selected checkout's
`Library/ResDB` or silently relax the declared 100% correctness boundary.

## 5. MCP non-blocking invariant

All five MCP tools run outside the Unity process and operate only on a validated
immutable SQLite revision. A query must not:

- call Unity or `AssetDatabase`;
- invoke Editor IPC or wait for the Unity main thread;
- trigger producer build, reconcile, import, refresh, or generation switching;
- wait for a newer producer or consumer generation to become ready; or
- take a lock required by Unity fact capture or publication.

While Unity builds a replacement, admitted queries remain pinned to the old
complete immutable generation. A later call may select the new generation only
after its atomic consumer pointer switch. `require_fresh=true` fails with the
bounded freshness error when the current generation is not fresh; it does not
wait for convergence.

The single-process, single-database-worker, bounded-queue contract remains in
force. This prevents direct main-thread coupling but does not prove that CPU,
memory, and disk contention are harmless. Phase 5 must measure Unity and MCP
under concurrent load.

## 6. Measurement-only POC

The first Phase 5 implementation is instrumentation, not production activation. It
must isolate timings for candidate enumeration, Unity fact capture, snapshot
work, SQLite construction, validation, and first-query readiness. It also
records:

- eligible Asset and direct-edge counts plus type distribution;
- Unity main-thread work-unit and Unity API call p50/p95/p99/max durations;
- total Editor-unresponsive intervals and cancellation latency;
- MCP status, Search, Get, Dependencies, and References p50/p95/max latency
  while normal Unity operations and producer work are active;
- process CPU time, system CPU, disk throughput, available memory, peak working
  set, steady-state working set, and post-drain working set;
- queue high-water, busy, timeout, cancellation, connection, worker, and full
  generation-validation counts; and
- the exact project, checkout, settings, package, Unity, sidecar, .NET, SQLite,
  machine, and run-mode identity.

POC state and reports live only below
`Library/ResDB/reports/phase5-large-project-v1/`. Before a separately approved
representative-project canary, the harness must not create producer activation,
switch production producer/consumer pointers, modify MCP configuration, or
write Unity Assets, `.meta`, or ProjectSettings.

### 6.1 10A implemented boundary

The accepted 10A harness is explicit and measurement-only:

- `Run Cold` and `Run Warm` advance authoritative Unity capture and shadow
  snapshot publication from Editor updates with a 2 ms/32-operation work unit.
  The harness pauses while Unity compiles, imports, or changes Play Mode and
  supports bounded cancellation at the next update boundary.
- Each run owns one short, unique
  `Library/ResDB/reports/phase5-large-project-v1/work/<8-hex-id>` workspace. The
  sidecar accepts only that exact project-relative shape; absolute paths,
  traversal, extra suffixes, and all other `Library/ResDB` locations fail
  closed. Short workspace and atomic temporary names preserve containment while
  avoiding Unity 2022 Windows path failures.
- The workspace contains the shadow producer state/export and shadow consumer
  index. The project-local sidecar's `measure-build` operation validates that
  snapshot, constructs and fully validates SQLite, commits only the shadow
  consumer pointer, opens one read session, and performs one bounded Search.
- Before and after fingerprints cover producer activation, production producer
  and consumer state, the active runtime descriptor, ProjectSettings, and the
  project-level Codex configuration. Any changed guard fails the report.
- Per-run JSON and Markdown plus `latest` aliases remain below the report root.
  The JSON includes exact project/run identity, counts and type distribution,
  producer/API/main-thread distributions, resource and I/O samples, sidecar
  stage timings, first-query readiness, isolation guards, and the terminal
  verdict.

Cold and warm are labels for separately controlled observations; the harness
does not pretend to evict Unity, operating-system, or storage caches. The cold
run must be performed first under a declared machine state and the warm run
afterward. A producer resource-limit refusal is evidence and must not be
overridden by lowering the safety gate.

10A validates instrumentation and isolation. It does not exercise sustained
MCP load, normal Editor work during a representative build, or a
100,000-plus-Asset project. Those remain 10B and require separate approval.

## 7. Phase 5 slices and exit

1. **10A - Measurement harness:** implement and validate isolated stage and
   main-thread telemetry without activating production indexing.
2. **10B - Concurrent canary:** after explicit approval, run a representative
   100,000-plus-Asset build while bounded MCP query load and normal Unity work
   execute concurrently.
3. **10C - Route decision:** publish an approve, defer, or reject decision for
   Route A, Route B, or a newly screened alternate. Only an approved decision
   may enable continuous large-project production.

Failure to meet correctness, project isolation, resource bounds, MCP
non-blocking behavior, or the selected responsiveness boundary stops the route.
The report must preserve the failure and must not retry or activate production
automatically.
