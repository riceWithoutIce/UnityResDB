# Unity YAML Document-Range Parallelism v1 Contract

Status: rejected by its locked POC. This contract is retained as the historical
full-boundary-index experiment and its frozen rejection criteria. It is not
eligible for integration, production activation, parameter adjustment, or
another attempt under the same identity.

Contract identity:

```text
unity-yaml-document-range-parallelism/v1
```

The locked maximum-Scene attempt reached the shared deadline after completing
the required full sequential boundary index and before complete range parsing.
It committed zero Facts and released its owned resources. Per this contract,
the result rejects v1 without raising the deadline or changing lane count.

`unity-yaml-document-range-parallelism/v2` is a separate size-targeted POC. It
does not reinterpret, tune, or rerun this result.

## 1. Decision

The historical POC was authorized to parse one large Unity Scene through a
bounded number of virtual ranges formed only at complete Unity YAML document
boundaries. It exists to test whether independent instances of the selected
Parser engine can reduce wall time without changing source assets, graph
semantics, or resource safety.

- Version 1 admits only `unity_yaml_scene` inputs selected by a locked large
  Scene classification. It does not admit Prefabs or other Provider kinds.
- The lane matrix is exactly `1`, `2`, and `4`. More lanes require a later
  versioned decision.
- Every lane uses an independent Parser and Provider instance of the same
  selected engine and implementation version. This is not a second Parser
  engine and is not runtime Parser fallback.
- The feature is disabled by default and may run only through an explicit POC
  entry point with a versioned configuration identity.
- A POC pass makes the route eligible for integration planning only. It does
  not activate the route in an automatic build.

The POC must preserve the complete-file result. Faster partial coverage is a
failure, not a degraded success.

## 2. Controlling contracts

This contract narrows an experiment within these existing boundaries:

- `external-source-parser-v1.md` controls accepted syntax, Provider semantics,
  Fact and Evidence meaning, stable source/meta capture, and file outcomes.
- `large-unity-yaml-budget-v1.md` controls size classification and bounded
  file budgets. A size profile does not activate this POC.
- `index-worker-control-v1.md` controls one Worker, bounded scheduling,
  cancellation, staging, and atomic publication.
- `manual-large-scene-v1.md` defines a conditional fallback only if this POC
  is rejected and that fallback is later enabled explicitly.

Where another contract prohibits splitting, this contract authorizes only a
logical, in-process partition of one immutable byte stream at validated YAML
document boundaries. It never authorizes physical files, source copies,
reserialization, reimport, or source modification.

## 3. Source immutability and read ownership

One `ParallelParseSession` owns one locked, read-only source handle for the
complete attempt. The handle participates in the ordinary stable-source/meta
pair contract and is the authority for the complete source length, SHA-256,
and identity evidence.

- The source is never opened for write and no source-side lock, marker, or
  metadata is created.
- The POC does not create per-document YAML files, a rewritten Scene, a full
  source copy, or a temporary source mirror.
- Lanes use bounded read-only views or positional readers derived from the
  session handle. They never own independently reopened path handles.
- A view cannot expose bytes outside its assigned range and cannot retain an
  unbounded mapping or decoded copy of the source.
- Source and `.meta` identity are revalidated before provisional results may
  complete. Change, replace, move, delete, or identity mismatch fails the
  complete file with zero committed Facts.
- POC reports, receipts, spills, and cleanup state are generated only beneath
  the current Unity project's `Library/ResDB` directory.

No POC action may modify source assets, `.meta`, package state, project
settings, version-control state, or user-level tool configuration.

## 4. Sequential boundary index

Before any lane starts parsing, the session performs at most one sequential
index pass from byte zero through EOF. The pass simultaneously:

1. computes the authoritative streaming SHA-256 and byte count;
2. validates strict UTF-8, including an optional UTF-8 BOM only at byte zero;
3. accounts for LF and CRLF physical lines;
4. validates the Unity YAML directive envelope, including `%TAG`; and
5. records every complete `--- !u!<classId> &<anchor>` document header and its
   optional `stripped` marker.

The boundary recognizer uses the same header grammar accepted by the Parser
contract. It does not treat an arbitrary `---` substring, comment, quoted
Scalar, or block-Scalar content as a boundary. An ambiguous or malformed
candidate header fails the POC file; it is never guessed into a range.

For every document, the immutable boundary index records at least:

```text
global_document_ordinal
start_byte_offset
end_byte_offset_exclusive
start_physical_line
class_id
anchor
stripped
```

The index may use bounded memory or a bounded disk-backed representation under
`Library/ResDB`. Its record count, bytes, and spill growth remain inside the
shared session budget. Lane work cannot enter `Running` until the index is
closed, the complete hash reaches EOF, and the source length matches the
attempt identity.

## 5. Virtual range construction

Ranges are deterministic groups of adjacent, complete documents.

- A document starts at its validated header and ends immediately before the
  next validated document header or at EOF.
- The source envelope before the first document belongs to the first range for
  byte accounting.
- Every source byte belongs to exactly one parse range after the index pass.
  Ranges have no gap, overlap, duplication, or speculative look-behind read.
- A lane consumes its source bytes once in ascending order. Backpressure may
  pause the lane but cannot cause source-range replay.
- Partitioning balances adjacent documents into at most the requested lane
  count. It does not create one task, channel, or buffer per document.
- A Unity YAML document, Scalar, event, or object mapping is never divided
  between ranges. Fixed-byte chunking is forbidden.

Only the first range contains the original BOM and directive envelope. A later
lane may receive the already validated directive context as immutable Parser
control metadata or as a fixed, bounded in-memory Parser prologue. Such a
prologue may reproduce only the validated directives; it is not a source byte,
does not participate in hashing or Evidence coordinates, and cannot alter a
document header or body.

The POC locks a dominant-document guard before acceptance. If one indivisible
document or Scalar prevents a meaningful bounded partition, the source is
`range_parallelism_ineligible`. The POC does not split that structure, add
lanes, or raise a deadline to manufacture a pass.

## 6. Session lifecycle and ownership

The complete resource owner is `ParallelParseSession`. Its state machine is:

```text
Created
  -> BoundaryIndexed
  -> Running
  -> Draining
  -> Completed | Failed | Cancelled
  -> Disposed
```

The session exclusively owns and accounts for:

- the source handle, source identity lease, boundary index, and read-only
  views;
- per-lane Parser and Provider instances;
- every buffer, decoder, channel, FactBatch lease, and staging lease;
- every lane task, coordinator task, cancellation source, and registration;
  and
- all range receipts and terminal evidence.

Every spawned task is a joined child of the session. Fire-and-forget work is
forbidden. Terminal state is not reported until channel completion is
observed, every task is awaited, all provisional work is accepted or rolled
back, and all owned resources are disposed. `Disposed` is required after every
success, failure, cancellation, timeout, identity change, and process-level
recovery path.

The terminal receipt records acquired and released counts for handles, views,
buffers, channels, tasks, cancellation registrations, and staging leases. All
counts must balance exactly to zero before the session can pass acceptance.

## 7. Shared deadline and resource envelope

The POC uses one fixed 120-second file deadline shared by all lanes. It begins
before source-handle acquisition. A successful attempt must finish all of the
following before that deadline:

- the sequential hash and boundary-index pass;
- range construction and view acquisition;
- all Parser, Provider, and FactBatch work;
- Aggregator drain and range-receipt validation;
- source/meta stability revalidation; and
- the successful terminal drain required before the file result is accepted.

If the deadline expires, no Parser or Provider work may continue. Cancellation,
failure drain, rollback, and disposal then use their separate locked cleanup
bound; that bound grants no additional parsing time and cannot convert the
attempt from `file_timeout` to success.

The value is the v1 POC acceptance boundary, not a production timeout or
permission to mutate `large-unity-yaml-budget/v1` numeric policy.

Lane counts `1`, `2`, and `4` use the same total memory, CPU, disk, queue,
staging, cancellation, and job envelopes. Four lanes do not multiply a hard
limit by four. Admission reserves the locked operating-system, Unity Editor,
ordinary-asset, and query headroom before lane work starts.

At most one large Scene file may use in-file parallelism at a time. The Worker
does not create another Worker or SQLite writer, and ordinary work cannot be
starved by lane tasks. Pressure lowers or cancels admitted concurrency; it
never raises a resource limit or creates an unbounded queue.

## 8. Failure, cancellation, and rollback

The first observed lane, Parser, Provider, resource, timeout, identity, or
coordinator failure cancels all sibling lanes. The session then:

1. stops new range and FactBatch admission;
2. completes or faults bounded channels;
3. drains and awaits every child task within the cancellation bound;
4. rolls back every provisional Fact and Evidence record for the source;
5. validates ownership and range receipts; and
6. disposes every session resource.

The whole source reports one failed attempt with zero committed Facts. No
successful range may become visible independently.

When several failures race, the primary file failure is selected
deterministically by the smallest original global document ordinal and then
the smallest original byte offset. A session-level failure without a document
coordinate uses the phase's defined sentinel coordinate. Other failures remain
secondary diagnostics and do not change the primary result by timing.

The same attempt never falls back automatically to one lane, another lane
count, a second Parser engine, or the manual-large-scene policy. A retry is a
new explicitly authorized attempt with a new receipt; it cannot reuse partial
work from the failed session.

## 9. Aggregation and coordinate fidelity

Each lane emits provisional events stamped with its range identity and the
original document-coordinate base. Before semantic aggregation, local Parser
coordinates are remapped to:

- the original global document ordinal;
- the original physical line and byte offset;
- the original Unity class ID, document anchor, and `stripped` state; and
- the same Evidence path and occurrence coordinates produced by the
  sequential contract.

Synthetic Parser control metadata never appears in source coordinates.
CRLF counts as one physical line, and byte offsets always refer to the original
UTF-8 source.

The Aggregator remains the single owner of canonical normalization,
deduplication, staging, and commit. Completion requires a range receipt for
every assigned interval proving:

- ordered, adjacent byte intervals cover the source exactly once;
- ordered document ordinals have no gap, overlap, or duplicate;
- every admitted range reached one terminal state; and
- all successful Facts and Evidence entered the complete-file canonical
  digest.

Lane completion order cannot affect Facts, Evidence, failure selection,
SQLite row content, or the published generation identity.

## 10. POC evidence and acceptance

The locked POC matrix contains syntax fixtures and read-only representative
inputs. It covers BOM/no-BOM, LF/CRLF, `%TAG`, `stripped`, many small documents,
uneven document sizes, a dominant document, large Scalar content, cancellation,
source replacement, Parser failure, Provider failure, channel backpressure,
and hard resource pressure.

Acceptance requires all of the following:

- The source and `.meta` are byte-for-byte unchanged, and their stable
  identity evidence remains valid.
- On every sample that completes in all modes, `1`, `2`, and `4` lanes produce
  identical canonical Facts and Evidence digests and identical file coverage.
- The locked maximum Scene completes with `4` lanes inside the one shared
  120-second deadline, including indexing, aggregation, stability checks, and
  drain. Its complete Facts and Evidence pass the established semantic oracle.
- Range receipts prove every source byte and document was consumed exactly
  once after the one allowed index pass.
- Cancellation and every injected failure produce zero committed Facts and
  leave no running child task or retained session resource.
- Handle, view, buffer, channel, task, registration, and staging lease counts
  return exactly to zero after every attempt.
- Working Set and managed-heap samples need not return bit-for-bit to their
  starting values after each GC cycle, but repeated cold and warm runs must not
  show sustained attempt-over-attempt growth.
- Shared memory, CPU, disk, queue, cancellation, Unity, ordinary-asset, and
  query headroom gates all remain within their locked bounds.
- Reports and spills remain under `Library/ResDB`; tracked artifacts contain
  no consumer identity, source path, source content, or run-specific evidence.

If the maximum Scene still reaches the shared 120-second deadline at four
lanes, if an indivisible document prevents useful partitioning, or if any
correctness, identity, resource, cancellation, ownership, or aggregation gate
fails, the route is rejected. The deadline, lane count, sample set, and hard
limits are not changed after observing the result.

## 11. Decision outcome

```text
LOCKED POC FAIL
  -> reject document-range parallelism v1
  -> manual-large-scene/v1 becomes an eligible conditional fallback
  -> a separately versioned v2 POC may be evaluated without changing v1
```

This outcome does not change production automatically. Fallback after the
failure requires its own explicit enablement; one failed attempt cannot switch
the project into manual mode. Version 2 retains its own independent POC and
integration decision boundary.

Any production request, settings, status, receipt, coverage, or generation
schema change requires the owning protocol's normal versioning and compatibility
review. This POC contract does not mutate an existing production schema.

## 12. Non-goals

This contract does not approve:

- physical Scene splitting, per-document files, source copies, reserialization,
  preprocessing, reimport, or any source or `.meta` modification;
- fixed-byte chunks or splitting one YAML document, Scalar, mapping, or event;
- multiple Worker processes, multiple Aggregators, multiple SQLite writers,
  distributed parsing, or unbounded tasks;
- a different Parser engine in any lane or runtime fallback between engines;
- more than four lanes, per-lane deadlines, or resource limits multiplied by
  lane count;
- production activation, automatic retry with another lane count, or automatic
  transition to manual mode;
- Scene filtering, partial-file publication, or degraded correctness; or
- Prefab or other Provider admission without a separate versioned decision.
