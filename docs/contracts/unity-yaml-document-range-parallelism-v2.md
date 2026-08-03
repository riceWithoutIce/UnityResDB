# Unity YAML Size-Targeted Document-Range Parallelism v2 Contract

Status: historical and rejected by its locked representative attempt. The
synthetic v2 contract remains reproducible evidence, but the maximum-Scene
configuration must not be rerun or reinterpreted as eligible for integration.
The isolated-worker v3 hypothesis is governed by its own contract and does not
change this outcome.

Contract identity:

```text
unity-yaml-document-range-parallelism/v2
```

Locked POC configuration identity:

```text
unity-yaml-document-range-parallelism-v2-size128m-window16m-workers4-deadline120s
```

## 1. Decision and selection record

Version 1 required one complete sequential SHA-256, UTF-8, and document-boundary
index before any Parser lane could start. Its locked maximum-Scene attempt
reached the shared deadline after the complete index and before range parsing
could finish. That result rejects the v1 architecture. It does not establish
that complete-document parallelism itself is slower than the single-stream
baseline.

Version 2 evaluates a different hypothesis:

> A large Scene can be divided near fixed byte-size targets by bounded local
> boundary probes, then processed by a fixed worker pool while one concurrent
> integrity scanner produces the complete hash and progressive global
> coordinate bases.

The alternatives are recorded as follows:

| Candidate | Decision | Reason |
| --- | --- | --- |
| v1 complete boundary index before parsing | Rejected | The sequential all-document index was the locked attempt's critical barrier. |
| v2 size-targeted ranges with progressive integrity scan | Approved for limited POC | It removes the EOF admission barrier while preserving complete-file identity and coordinates. |
| Immediate manual-only fallback | Deferred, eligible but inactive | It remains available through `manual-large-scene/v1`; no POC result activates it automatically. |

The v2 candidate passes the pre-POC hard gates:

| Gate | Result | Evidence |
| --- | --- | --- |
| Target environment support | Pass | Uses the existing Windows, .NET, locked-handle, Parser, and Provider path. |
| Supported build and distribution path | Pass | Adds no dependency or runtime distribution mechanism. |
| Scoped generated data | Pass | Reports, receipts, and spills remain below project-local `Library/ResDB`. |
| Ignore and isolation behavior | Pass | Generated state remains disposable and outside tracked source. |
| Security and filesystem side effects | Pass | Source and meta remain read-only; no network, credential, or user-config access is added. |
| Repeatable validation and removal | Pass | The existing POC build, report, and owned-directory cleanup model remains applicable. |
| Clear integration boundary | Pass | The route is explicit, disabled by default, and cannot publish production data. |
| Advantage over the baseline | POC required | Removing the full-index barrier is plausible; end-to-end time, memory, and semantic parity remain unproven. |

A POC pass permits only a separate integration-planning decision. A POC failure
rejects v2 without changing production or automatically enabling manual mode.

## 2. Locked POC configuration

The v2 POC uses these exact generic values:

| Parameter | Locked value |
| --- | ---: |
| Eligible Provider kind | `unity_yaml_scene` |
| Parallel activation threshold | `256 MiB` (`268435456` bytes) |
| Target logical range size | `128 MiB` (`134217728` bytes) |
| Boundary-search radius | `16 MiB` (`16777216` bytes) on each side |
| Small-tail threshold | `64 MiB` (`67108864` bytes) |
| Maximum merged logical range | `192 MiB` (`201326592` bytes) |
| Maximum logical range count | `32` |
| Maximum worker count | `4` |
| Maximum simultaneously running ranges | `4` |
| Maximum source size | `2047 MiB` (`2146435072` bytes) |
| Maximum document count | `4000000` |
| Shared complete-file deadline | `120` seconds |
| Maximum process Working Set | `1 GiB` (`1073741824` bytes) |
| Maximum session spill bytes | `1 GiB` (`1073741824` bytes) |

These are POC values, not production defaults. They are not selectable command
options in the locked maximum-Scene adjudication. Changing any value requires a
new configuration identity, a new reviewed contract version, and a separately
authorized attempt. No consumer, path, machine, or observed failure may alter
them in place.

Files below the activation threshold stay on the ordinary single-stream route.
The threshold does not change mandatory coverage, semantic rules, or the
ordinary file budget.

## 3. Controlling contracts

This contract narrows an experiment within these existing boundaries:

- `external-source-parser-v1.md` controls accepted syntax, stable source/meta
  capture, Parser and Provider semantics, Facts, Evidence, and file outcomes.
- `large-unity-yaml-budget-v1.md` controls size classification and complete-file
  budget semantics. It does not activate this POC.
- `index-worker-control-v1.md` controls one Worker, bounded scheduling,
  cancellation, staging, and atomic publication.
- `unity-yaml-document-range-parallelism-v1.md` remains the historical rejected
  full-index contract. v2 does not reinterpret or rerun it.
- `manual-large-scene-v1.md` remains an eligible but separately activated
  conditional fallback.

Where another contract prohibits physical splitting, this contract authorizes
only logical byte-range views over one immutable source handle. It never
authorizes source copies, temporary YAML documents, reserialization, reimport,
or source modification.

## 4. Source immutability and attempt ownership

One `ParallelParseSessionV2` owns one locked, read-only source handle for the
complete attempt. Every local probe, integrity read, and Parser range uses
positional access derived from that handle.

- The source and `.meta` are never opened for write.
- No source-side marker, lock file, rewritten Scene, full mirror, or physical
  YAML fragment is created.
- The source length, expected SHA-256, strong identity, and `.meta` identity are
  locked before range admission.
- Handle/path identity and `.meta` stability are revalidated before any
  provisional result may commit.
- Change, replacement, move, delete, hash mismatch, or meta drift fails the
  complete source with zero committed Facts.
- Generated files and cleanup evidence remain under the selected output
  project's `Library/ResDB`.

Local planning probes are closed before worker admission. During concurrent
work the session owns at most five read cursors derived from the one handle:
one sequential integrity cursor and four range views. No task independently
reopens the source path.

At most one large Scene v2 session is admitted in a process. It does not create
another Worker, process, SQLite writer, network listener, Unity dependency, or
AssetDatabase operation.

## 5. Size-targeted range planning

Logical range count is derived from bytes; it is not fixed to the worker count.
Worker count controls concurrency only.

Range planning starts at byte zero. At each step, a remaining interval of at
most `128 MiB` becomes the final range. Otherwise the planner:

1. Compute the nominal cut as `previous_actual_cut + target_range_bytes`.
2. Search candidate start offsets only in the bounded interval from
   `nominal - search_radius` through `nominal + search_radius`, clamped to the
   source.
3. Find complete candidate lines that match the exact reviewed Unity header
   grammar `--- !u!<classId> &<anchor>[ stripped]` at physical line start.
4. Select the candidate with the smallest absolute distance from the nominal
   cut. A tie selects the lower byte offset.
5. Require the selected offset to be greater than the previous cut and the
   provisional non-final range to remain from `112 MiB` through `144 MiB`.

The `+/-16 MiB` window bounds candidate header start offsets. To establish
physical-line start and finish a candidate at a window edge, a probe may inspect
one preceding byte and at most the Parser's inherited `160`-byte header limit
plus its line ending beyond the edge. Those guard bytes cannot become candidate
offsets, widen the search radius, or be retained as source content.

The first range starts at byte zero and owns the original BOM and directive
envelope. Every later range starts exactly at one validated Unity document
header. The final range ends at EOF.

Planning repeats from the previous actual cut, so boundary drift does not turn
later targets into percentages of the original file. Every locally cut
non-final range is between `112 MiB` and `144 MiB`. Tail handling is
deterministic:

- A remaining interval above `128 MiB` continues through another nominal cut.
- A final remainder from `64 MiB` through `128 MiB` becomes its own range.
- A smaller final remainder is merged with the preceding locally cut range when
  the combined interval is at most `192 MiB`.
- If that merge would exceed `192 MiB`, the small tail remains a separate final
  range.

`192 MiB` is the absolute maximum for any logical range. Only a merged final
range may exceed `144 MiB`; a separately retained final tail may be below
`64 MiB`. Tail resolution is included before enforcing the maximum count of
`32` logical ranges.

If no valid boundary exists in the search interval, two nominal cuts resolve
to the same header, the range count would exceed `32`, or a resulting range
exceeds its hard bound, the source is `range_parallelism_ineligible`. The POC
does not widen the window, split a document or Scalar, change target size, add
workers, or retry.

Local probes record only the selected cut receipts. They do not enumerate or
retain every document boundary in the source.

## 6. Concurrent integrity and coordinate scan

Version 2 still requires a standard complete-file SHA-256 and exact global
coordinates. It removes the complete-read admission barrier, not the integrity
requirement.

After bounded cut planning, one sequential integrity task and the Parser worker
pool run under the same shared deadline:

- The integrity task reads the source from byte zero through EOF through the
  locked handle.
- It computes the authoritative standard SHA-256 and exact byte count.
- It validates strict UTF-8, the optional byte-zero BOM, and the Unity directive
  envelope.
- It counts physical lines and valid Unity document headers without retaining a
  per-document object or full boundary table.
- At each planned cut, it publishes the immutable physical-line and global
  document-ordinal base for the next range.

Range zero has a known base and may start immediately after planning. Later
ranges become Parser-eligible only after the integrity task has validated every
byte before their cut and the complete header beginning at the cut. It then
publishes a zero-based byte offset, zero-based document ordinal, and one-based
physical line. The document base equals the number of valid headers strictly
before the cut; range zero starts with byte base `0`, document base `0`, and
physical-line base `1`. The POC never waits for integrity EOF merely to start
all parsing.

The scanner uses bounded reusable buffers and bounded per-range counters. Its
memory is proportional to the maximum range count, not the document count.
Header recognition must use a non-allocating grammar equivalent to the Parser
contract; one object, string, regex match, task, or collection entry per source
document is forbidden.

The integrity task is still a joined child of the session. Success waits for
its EOF hash and all Parser work. Hash, UTF-8, envelope, count, or coordinate
failure cancels every worker and commits zero Facts.

Each range receipt uses the half-open document interval
`[document_base, document_base + local_document_count)`. For every adjacent
pair, the earlier receipt's exclusive end must equal the next published base.
The summed Parser document count must also equal the scanner's EOF count. Any
mismatch is a complete-file coordinate failure.

## 7. Fixed worker pool and dynamic range queue

The v2 session owns exactly four worker tasks for the locked maximum-Scene POC.
It may create fewer active Parser instances only when fewer than four ranges are
eligible at a moment in time.

- Planned ranges are descriptors in canonical byte order.
- One bounded queue admits only ranges whose coordinate base is available.
- At most four ranges are running at once.
- A queued descriptor owns no cursor, view, Parser, Provider, buffer, or
  FactBatch lease.
- After dequeue, a worker derives exactly one bounded range view from the shared
  handle and creates one independent instance of the selected Parser and
  Provider. The worker owns them through a `try/finally` scope and releases all
  of them before its terminal receipt is accepted or it dequeues another range.
- A worker that finishes early takes the next eligible range; one slow range
  does not reserve a fixed quarter of the file or permanently idle another
  worker.
- Range descriptors and receipts do not create one thread, task, channel, or
  source handle per range.

The integrity task similarly owns and releases its sole cursor in its own
`finally` scope. Queue completion or cancellation can strand only inert
descriptors; it cannot strand a source view or Parser-side resource.

Only the first range receives the original directive envelope. A later Parser
may receive the already validated directives as fixed control metadata or a
bounded synthetic prologue. Synthetic bytes never enter source byte counts,
hashing, line counts, or Evidence coordinates.

The same Parser engine and implementation version are used in every range.
There is no alternate Parser, runtime Parser fallback, automatic worker-count
change, or manual-mode transition.

## 8. Aggregation and complete information

Every provisional event is tagged with its range identity and mapped through
the published range base to the original source:

- global document ordinal;
- physical source line and byte offset;
- Unity class ID, anchor, and `stripped` state; and
- the ordinary Evidence path and occurrence coordinates.

Each terminal range receipt records its byte interval, document interval,
bytes consumed, Fact and diagnostic counts, canonical digests, status, and
resource observations. Completion proves that:

- ordered byte intervals cover `[0, source_length)` exactly once;
- ordered document intervals contain no gap, overlap, or duplicate;
- every admitted range reached one terminal state;
- every successful range consumed its complete assigned interval; and
- all Facts, Evidence, and diagnostics entered the whole-file deterministic
  aggregation order.

The whole-session receipt also records monotonic offsets or durations for
planning completion, every coordinate-base publication, every range dequeue and
terminal transition, first Parser start, integrity EOF, aggregation, and final
drain. It records probe, integrity, and Parser bytes read separately, peak
simultaneously running ranges, Working Set, managed heap, queue depth, and spill
bytes. Overlapped durations are never summed and presented as wall time.

The Aggregator remains the single owner of normalization, deduplication,
staging, and commit. Worker completion order cannot affect output digests,
SQLite rows, generation identity, or failure selection.

Bounded canonical spill is allowed only under `Library/ResDB`. Spill files use
exclusive creation, are owned by one session, participate in the resource
ledger, and are deleted on success, failure, cancellation, or timeout. The
session never stores source content or a full source copy in spill.

## 9. Shared deadline and resource envelope

The one 120-second deadline begins before source/meta handle acquisition. It
includes:

- stable source/meta admission;
- bounded boundary probes and range planning;
- the complete integrity and coordinate scan;
- all Parser, Provider, and FactBatch work;
- range drain, ordered aggregation, and receipt validation;
- source/meta stability revalidation; and
- the successful terminal drain required before acceptance.

Cancellation, rollback, and disposal use a separate bounded cleanup allowance.
That allowance grants no additional parsing time and cannot convert a timeout
to success.

All tasks share one `1 GiB` Working Set limit, one `1 GiB` spill limit, one CPU
and disk envelope, and the ordinary Worker, Editor, query, and operating-system
headroom. Limits are not multiplied by range or worker count.

The session resource ledger covers at least:

- source and meta handles, source identity lease, and integrity task;
- local-probe and worker views;
- Parser and Provider instances;
- reusable buffers, decoders, bounded queue, and FactBatch leases;
- worker, coordinator, cancellation, and registration ownership;
- range descriptors, receipts, staging, and spill handles/files.

Every acquired count must equal its released count before an attempt can pass.

## 10. Failure, cancellation, and rollback

The first boundary, scanner, worker, Parser, Provider, resource, timeout,
identity, aggregation, or coordinator failure cancels the complete source.
The session then:

1. stops new range and FactBatch admission;
2. completes or faults bounded channels;
3. drains and joins the integrity task, every worker, and every coordinator;
4. rolls back every provisional Fact and Evidence record;
5. records terminal receipts for all admitted ranges;
6. removes every owned spill; and
7. disposes all session resources.

The complete source reports zero committed Facts. Successful ranges never
become independently visible.

Racing failures are selected deterministically by phase, then the smallest
global document ordinal, byte offset, and range ordinal. Sibling cancellation
does not replace the initiating failure.

The same attempt never retries with a different target size, search window,
range count, worker count, deadline, Parser, or manual policy.

## 11. POC evidence and acceptance

The synthetic contract matrix covers at least:

- source sizes below, at, and above the activation threshold;
- cuts on exact headers and near both search-window edges;
- BOM/no-BOM, LF/CRLF, directives, `stripped`, and global coordinates;
- header-like text in comments, quoted values, and block Scalars;
- many small documents, uneven document density, and a large indivisible
  document;
- final tails below, at, and above `64 MiB`;
- maximum range count and count overflow;
- progressive coordinate-base publication and dynamic worker reuse;
- `1`, `2`, and `4` worker scheduling over one identical range plan;
- hash mismatch, malformed UTF-8/header/envelope, source/meta replacement, and
  same-length mutation;
- Parser, Provider, queue, spill, memory, timeout, and caller cancellation;
- zero partial commitment, complete task join, spill cleanup, and repeated
  resource balance.

The locked representative adjudication then runs exactly one maximum eligible
Scene attempt with the fixed v2 configuration and four workers. It has no
retry, tuning, fallback, or alternate deadline option.

Acceptance requires all of the following:

- The source and `.meta` remain byte-for-byte unchanged and match locked
  identity evidence.
- Every completing `1/2/4` fixture run produces identical canonical Facts,
  Evidence, diagnostics, and coverage.
- The locked maximum Scene completes inside 120 seconds, including integrity,
  parsing, aggregation, identity checks, and successful drain.
- Session timing proves that Parser work started before integrity EOF and that
  no later range started before its own coordinate base was published.
- Every source byte and document is covered exactly once.
- Global coordinates match the single-stream semantic oracle.
- Zero Facts commit on every injected or observed failure.
- Working Set, spill, disk, queue, task, cancellation, and coexistence limits
  remain inside their locked bounds.
- Every handle, view, Parser, Provider, buffer, channel, task, registration,
  staging lease, and spill returns to zero.
- Repeated synthetic cold/warm runs show no sustained resource growth.
- Tracked artifacts contain no consumer identity, consumer path, source
  content, or run-specific evidence.

The comparison baseline is end-to-end completion, not bytes scanned. A faster
integrity scan, a running worker, or more provisional Facts is not a pass.

## 12. Decision outcome

```text
v2 POC PASS
  -> eligible for separate integration planning
  -> production remains unchanged

v2 POC FAIL
  -> reject document-range parallelism v2
  -> manual-large-scene/v1 remains eligible for explicit activation
  -> production remains unchanged
```

Neither outcome automatically enables, disables, or reconfigures manual mode,
degraded publication, large-file budgets, Worker protocols, or production
parallelism.

The locked representative v2 attempt selected `FAIL`. Its complete-file
deadline expired with zero committed Facts, so the v2 configuration is
rejected. Run-specific timestamps, paths, identities, hashes, and performance
evidence remain only in generated acceptance artifacts. The later
`unity-yaml-document-range-parallelism/v3` contract defines a distinct
isolated-worker hypothesis; it is not a retry of this configuration.

## 13. Non-goals

This contract does not approve:

- physical Scene splitting, source copies, temporary YAML fragments,
  reserialization, preprocessing, reimport, or source/meta modification;
- percentage-based fixed four-way partitioning;
- fixed-byte cuts that can divide a YAML document, Scalar, mapping, or event;
- a complete retained document-boundary index;
- more than four concurrent workers or one task/channel/handle per range;
- multiple Worker processes, Aggregators, or SQLite writers;
- a different Parser engine or runtime Parser fallback;
- Prefab or other Provider-kind admission;
- unbounded local boundary search, queues, buffers, Facts, diagnostics, spills,
  tasks, memory, disk, or cleanup;
- production activation, automatic retry, automatic manual fallback, or
  degraded correctness; or
- consumer-specific thresholds, paths, defaults, evidence, or overrides.
