# Index Worker Control v1 Contract

Status: accepted Integration B Worker baseline; request-v3 execution-profile
and document-range route connected with generated contract coverage.

The v1 and v2 request envelopes are retained as historical protocols.
Document-range settings integration first added the required handoff in
`resdb-index-worker-request-v2`; request v3 retains it and adds the immutable
production execution profile; see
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

TASK-094 adds opt-in memory-policy launch envelopes
`resdb-index-worker-request-v4` / `resdb-index-worker-result-v4`, plus the direct
Full Rebuild handoff/result v4 envelopes. Their independent attempt budget and
bounded terminal summary are defined in
[Production Execution Profile, section9](production-execution-profile-v1.md#9-adaptive-worker-memory-policy-alignment--2026-10-14).
Non-policy v3 requests/results and v1 profile hashes remain unchanged.

The service writes one immutable canonical request:

```text
resdb-index-worker-request-v3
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
- one registered execution-profile ID, version, canonical hash, activation
  epoch, and complete Parser, queue, FactBatch, input-byte, Working Set,
  available-memory, elapsed-time, heartbeat, and test-delay bounds; and
- whether publication requires `valid_complete` rather than
  `valid_degraded`.

Before source access, the parent and production child both recompute the profile
hash and require the exact package registry tuple. Unknown members, alternate
casing, noncanonical JSON, missing final LF, oversized controls, unregistered or
drifted profiles, incomplete receipts, and mismatched plan or Manifest identities
fail closed.

The Worker atomically replaces one status document:

```text
resdb-index-worker-status-v1
```

Status records the job and launch identity, PID, process start time, monotonic
heartbeat sequence, UTC heartbeat time, phase, processed/total records, and
cancellation observation. PID alone is not an owner identity.

`Update` first merges phase, cancellation, and monotonic processed-record state
into one lock-protected in-memory snapshot. Same-phase record completion does
not perform durable I/O. The fixed heartbeat interval publishes the latest
snapshot, while startup, a phase change, the first cancellation observation,
and every terminal phase publish immediately. Timer, phase, cancellation, and
disposal paths share one serialized publication boundary.

`heartbeat_sequence` numbers successfully published durable snapshots, starts
at one, and increases by exactly one per publication. It is not an in-memory
update counter. In result v3 it therefore equals
`performance.heartbeat_durable_write_count`; `processed_records` never
decreases across published snapshots. Each publication retains the existing
temporary-file write, `Flush(true)`, atomic replacement, and bounded Windows
sharing/lock-violation retry behavior.

Library readers open the status document with delete sharing so observation does
not block atomic replacement. A temporary external reader that omits delete
sharing may still overlap one replacement on Windows: only native sharing and
lock violations are retried, at 5 ms intervals for at most 200 ms. Other I/O
failures and contention beyond that fixed budget fail closed; the prior
canonical status remains intact and the uncommitted temporary file is removed.

The historical Worker terminal result is:

```text
resdb-index-worker-result-v1
```

The request-v2 Worker wrote its successor:

```text
resdb-index-worker-result-v2
```

The v2 result retains the v1 terminal fields and adds one bounded
`resdb-index-worker-v4-attempt-summary-v1`. The summary binds the pinned
settings hash, epoch, and effective-profile hash; counts ordinary, admitted,
completed, and failed decisions; retains bounded reason counts; and carries
order-independent decision and detailed-receipt set digests. Ordinary routes
do not add per-file payloads to the result. Every admitted source has one
separate detailed receipt capped at 256 KiB, and a published result requires
the summary to be complete.

The current Worker writes:

```text
resdb-index-worker-result-v3
```

The v3 result retains every v2 field with its existing meaning and adds one
required, fixed-shape `performance` object. Its cumulative counters are numeric
observations only and contain no logical path, physical path, source content,
GUID, hash, or other consumer data:

| JSON member | Unit and boundary |
| --- | --- |
| `stable_reader_source_read_bytes` | Bytes read by Stable Reader source full-content and pair-revalidation passes |
| `stable_reader_source_read_microseconds` | Microseconds spent in those source read/hash passes |
| `stable_reader_meta_read_bytes` | Bytes read by Stable Reader meta full-content, pair-revalidation, and ordinary-Provider final-validation passes |
| `stable_reader_meta_read_microseconds` | Microseconds spent in those meta read/hash passes |
| `ordinary_provider_source_read_bytes` | Bytes read through the ordinary Unity YAML Provider source stream; document-range reads are excluded |
| `ordinary_provider_source_read_microseconds` | Microseconds spent in underlying reads of that ordinary source stream; Parser work is excluded |
| `ordinary_provider_attempt_count` | Ordinary Unity YAML Provider attempts entered after document-range routing declines admission; in-flight attempts that later fail or are cancelled are included |
| `ordinary_provider_execution_microseconds` | Microseconds from entry into the ordinary route through source open, Provider `Execute`, terminal source/meta validation, terminal publication, and resource disposal |
| `ordinary_provider_bridge_publication_microseconds` | Microseconds spent synchronously converting Provider messages and publishing them through the Aggregator bridge, including bounded-queue waits |
| `aggregator_writer_operation_count` | Logical SQLite writer operations that returned successfully; a later failure that rolls back their containing transaction does not erase observed work |
| `aggregator_writer_operation_microseconds` | Microseconds spent in logical writer operations plus their enclosing transaction begin, commit, or rollback boundaries |
| `aggregator_transaction_count` | Top-level physical SQLite writer transaction boundaries attempted during the Aggregator runtime epoch, including bounded queue-drain batches, finalization transactions, and individual finalization autocommit commands |
| `aggregator_commit_count` | Those physical runtime writer boundaries that committed or whose autocommit command successfully completed; a failed or rolled-back boundary increases only the transaction count |
| `heartbeat_update_count` | Calls that merge state through the heartbeat `Update` API; not a durable-write count |
| `heartbeat_durable_write_count` | Successfully published durable heartbeat snapshots |
| `heartbeat_durable_write_microseconds` | Microseconds spent publishing those successful durable snapshots |

The ordinary Provider execution total includes source reads and synchronous
bridge publication. Therefore
`ordinary_provider_execution_microseconds - ordinary_provider_source_read_microseconds - ordinary_provider_bridge_publication_microseconds`
is the bounded estimate for Parser/structure processing plus terminal
validation and other ordinary-route work. The contract does not name that
remainder pure Parser time. Document-range v4 execution and publication are
excluded from all three ordinary Provider observations. Attempt, execution,
source-read, and bridge totals retain partial work in failed and cancelled
terminal results.

The Aggregator transaction metric epoch begins only after database schema,
staging metadata, connection PRAGMAs, and optional baseline attachment are
complete. Those constructor operations are excluded. Within the epoch, every
top-level writer boundary is observable: a successfully opened explicit
transaction or an attempted autocommit command increases transaction count,
and only a successful commit or successfully completed autocommit increases
commit count.

The single Aggregator reader waits for one message, then drains only the
currently available contiguous messages in original order. It never waits for
another producer to fill a batch. The production policy admits at most 32
logical SQLite writer operations and at most 4 MiB of declared serialized
FactBatch/target-catalog work per transaction; an independent 64-message hard
ceiling also bounds messages that do not write SQLite. Internal test policies
may lower either working bound but cannot exceed the hard 64-message/operation
and 4 MiB ceilings. A message outside the remaining budget is retained as the
first message of the next transaction.

Identity acceptance, attempt start, FactBatch, and attempt terminal mutations
therefore share physical transactions when they are already queued and within
both budgets. Each FactBatch and terminal mutation retains its internal atomic
sequence inside the enclosing transaction. Target resolution, candidate-state
finalization, validated-state publication, and the final `PRAGMA optimize`
maintenance command remain separately observable finalization boundaries.
Cancellation is checked before each queued message and immediately before
commit. Any exception or cancellation rolls back the current transaction;
bounded batches prevent an unbounded cancellation gap, and no candidate is
published before validation completes.

Normal input completion drains and commits every already accepted bounded batch
before candidate finalization begins. Dispose closes input and waits for that
same single writer; it does not create another drain or connection. When the
Worker cancellation token is set, the active batch rolls back and remaining
queued publishers are released by channel completion. Failure, cancellation,
or disposal before successful validation leaves only an unpublishable staging
candidate, so the previous active generation remains selected.

All counters are non-negative cumulative totals. A failed or cancelled Worker
captures them only after scheduled Parser work has stopped and the Aggregator
writer has committed or rolled back its current bounded batch and released its
queue. Cancellation may leave accepted messages unprocessed, so published and
processed message totals expose that partial boundary rather than being forced
equal. The existing processed, identity, Provider attempt, Fact, Parser
concurrency, writer ownership, queue high-water, and backpressure fields retain
observed partial progress instead of using zero as an unknown-value sentinel.
Result-v2 is not silently decoded as v3;
missing required v3 observations, unknown members, and alternate schemas fail
closed.

The retained terminal counters keep their pipeline-boundary meanings:
`processed_record_count` counts complete Manifest-record callbacks;
`identity_count` counts identities accepted into the Aggregator input;
`provider_attempt_count` counts Provider routes entered by the Worker, including
routes that later fail or are cancelled; and `fact_count` counts Facts processed
from accepted FactBatch messages, including provisional Facts later rolled back.
These observations do not imply candidate publication or committed graph Facts.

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
8. for structured Unity YAML, evaluate the pinned mode, Provider capability,
   absolute activation threshold, and source/meta identity. An ordinary
   decision uses the existing Provider path. An admitted decision enters the
   single v4 session gate, plans complete-document ranges, runs independent
   Parser lanes with the integrity/reduction lane, and never falls back;
9. stream reviewed `.meta externalObjects` and ordinary Unity YAML FactBatch
   messages through attempt-scoped provisional staging. A successful admitted
   v4 reduction emits its complete reduced Fact set as one `unity_yaml_v1`
   Provider attempt; an admitted failure emits no committed Facts and fails the
   Worker job;
10. hash the same source handle consumed by an ordinary Provider, re-read
   `.meta`, and compare the sealed pair before its completion terminal may
   commit provisional facts. The v4 integrity/reduction receipt performs the
   corresponding complete identity and parity checks before reduction commit;
11. seal the complete candidate catalog, validate SQLite and candidate
    completeness, and enforce all hard limits before publication; and
12. copy, validate, commit, and atomically select one immutable generation.

The Stable Reader currently completes one full source/meta identity read before
the routing decision. An admitted v4 attempt then performs its own planning,
Parser, integrity, and reduction reads. Detailed receipts separate
`identity_read_bytes` from v4 logical source-read accounting; isolated v4
measurements therefore cannot be reported as complete Worker timings.

The current full/replacement Worker streams the complete Manifest. Incremental
transaction optimization remains a later measured decision; it cannot weaken
the complete identity/catalog terminal or create one Worker per changed file.

## Aggregator and publication boundary

- All Provider tasks share one bounded Aggregator channel.
- One Aggregator reader owns one SQLite staging writer connection.
- FactBatch boundaries are bounded transport, not graph truth.
- Provider failure or cancellation deletes provisional facts. A structured
  identity cannot validate while its required Provider attempt is open.
- Internal v4 ranges never become independent Aggregator attempts. Only the
  complete deterministic reduction may emit one completion terminal.
- Planning or execution failure after v4 admission emits one failed Provider
  terminal, records one bounded detailed receipt, and aborts the candidate
  without ordinary Parser fallback.
- A validated baseline uses one generation-scoped read-only connection for
  last-known-good semantics.
- New candidates use Source Evidence v5. A v4 generation remains read-only
  query compatible but cannot be attached to an incremental candidate; that
  boundary returns `source_evidence_full_rebuild_required` before copying any
  baseline row. A complete Full Rebuild builds a fresh v5 candidate and leaves
  v4 selected until the existing atomic active-pointer commit.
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
- currently available logical writer operations coalescing into fewer physical
  SQLite transactions while operation-count, serialized-work, and absolute
  message ceilings each force deterministic batch boundaries;
- queue-empty batches committing immediately without waiting for another
  producer, and different physical transaction boundaries preserving identical
  attempt, evidence, edge, and logical-digest content;
- an exception or cancellation inside one transaction rolling back that whole
  batch, releasing the writer transaction and connection, retaining monotonic
  partial metrics, and preserving the previous active generation;
- concurrent status observers plus one temporary non-delete-sharing observer
  preserving atomic heartbeat replacement within the fixed retry budget;
- replacement publication while an already-open old SQLite reader remains
  pinned and queryable;
- concurrent launch rejection without creating a second child;
- cooperative cancellation preserving the previous active generation;
- hard input pressure preserving the previous active generation;
- published, failed, and cancelled terminals preserving monotonic partial
  Worker/Aggregator observations and required performance units;
- receipt mismatch and source-root escape failing before publication;
- `off`, `manual_only`, below-threshold, and unsupported-capability decisions
  retaining the ordinary route without v4 Parser start;
- admitted v4 success producing one atomic Provider attempt, and planning or
  execution failure producing zero committed Facts with balanced ownership;
- fixed-size, order-independent summary behavior across large ordinary-decision
  counts and a 256 KiB hard limit for each admitted detailed receipt;
- cleanup of one accurately marked abandoned staging directory while an
  unmarked sibling is preserved; and
- all writes remaining below project `Library/ResDB`.

Generated validation reports record fixture counts, normalized Facts, Parser
and Aggregator concurrency, SQLite writer ownership, queue high-water, and
Worker resources. Those observations remain report evidence rather than
tracked production budgets.

The generated external-Worker publication closure passes 78/78 with a bounded
256 MiB source split into exactly two complete-document ranges. Two independent
workers and Parser lanes completed concurrently, deterministic reduction emitted
one atomic Provider attempt, and one immutable `valid_complete` generation was
published. Result-v3, the detailed receipt, SQLite integrity, source/meta
preservation, zero fallback, balanced terminal ownership, and immediate source
release were all verified; no generated large-source residue remained.

## Out of scope

- Unity Window implementation and production Project Service installation;
- production physical-root discovery, Package resolution, exclusions, and
  automatic Watcher-to-Worker scheduling;
- project-local IPC and MCP query-manager reconnection;
- incremental WAL transaction and compaction optimization;
- generation retention/reclamation policy;
- locked production resource budgets; and
- repository-fixture Unity acceptance or representative-project acceptance.
