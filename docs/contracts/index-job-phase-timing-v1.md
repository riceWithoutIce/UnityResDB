# Index Job Phase Timing v1

## Purpose

This contract defines diagnostic, additive wall-time partitions for one Index Job at two process boundaries. It does not define a performance threshold and does not change any result, lifecycle, publication, acknowledgement, cancellation, rollback, or recovery decision.

The Project Service and Index Worker use independent monotonic clocks. A Worker receipt is nested evidence within the Service `worker_wait` phase. Worker ticks are never added to Service ticks, and timestamps from different processes are never subtracted.

## Files and schemas

Both immutable receipts live under the existing owned per-job control root:

- `<job-id>.worker-phase-timing.json`: `resdb-index-worker-phase-timing-v1`
- `<job-id>.job-timing.json`: `resdb-index-job-timing-v1`

Each file is strict canonical UTF-8 JSON without a BOM, ends with one LF, and is at most 65,536 encoded bytes. Missing, duplicate, unknown, noncanonical, oversized, or invalid fields fail timing decoding closed.

Publication uses a same-directory temporary file, a durable `Flush(true)`, atomic rename or replacement semantics, and the existing bounded retry for Windows sharing and lock violations. A job may publish at most one durable receipt of each schema. Re-observing identical bytes is idempotent; a conflicting existing receipt is measurement-invalid and is never overwritten.

## Common phase model

Each receipt contains:

- a positive `clock_frequency_hz`;
- a non-negative `total_duration_ticks`;
- a fixed ordered `phases` array;
- for each phase, `name`, `entered`, `completed`, and non-negative `duration_ticks`.

Phases are continuous and mutually exclusive from timer start to timer stop. Checked arithmetic is required, and `total_duration_ticks` equals the exact sum of every `duration_ticks` value.

An unentered phase has `entered=false`, `completed=false`, and `duration_ticks=0`. A controlled failure or cancellation preserves time in the interrupted phase with `entered=true` and `completed=false`; later non-terminal phases remain unentered. Terminal cleanup or convergence is entered and completed before a receipt can be published.

## Worker receipt

The fixed Worker order is:

1. `bootstrap_recovery`
2. `manifest_baseline`
3. `candidate_build`
4. `candidate_validation`
5. `publication`
6. `terminal_write_cleanup`

The timer starts at Worker entry before request validation, bootstrap, or recovery work. It stops after the terminal result is durably written and owned staging cleanup completes, immediately before diagnostic receipt construction and publication. The receipt write is excluded.

The receipt binds:

- `job_id`;
- `request_schema` and `request_sha256`;
- source-bound `worker_launch_id`;
- `result_schema` and `result_sha256`;
- `terminal_outcome` (`published`, `failed`, or `cancelled`);
- `published_generation`, present only for `published` and otherwise the canonical empty string.

Fast Worker request/result dispatch accepts each already-versioned canonical pair:
handoff v1/result v1, handoff v2/result v2, and the Full Rebuild v2 handoff
`resdb-index-worker-fast-handoff-v3` with result `full_rebuild_result_v3`.
The observer re-reads the same canonical handoff bytes and compares their SHA-256;
schema recognition never substitutes a later request or weakens the digest binding.

Controlled terminal paths publish a receipt when diagnostics remain writable. Invalid request input, a hard crash, forced termination, receipt construction failure, or a diagnostic write failure may leave the receipt absent. Receipt construction and publication are best-effort diagnostics after the canonical terminal result and owned staging cleanup; neither failure changes the Worker exit disposition, accepted terminal result, publication, prior generation, acknowledgement, or recovery state.

## Service receipt

The fixed Service order is:

1. `admission_claim`
2. `manifest_build`
3. `worker_launch_handoff`
4. `worker_wait`
5. `terminal_convergence`

The timer starts when a candidate job enters Service admission. External admission includes validation and claim ownership; internal admission does not invent an external claim. The timer stops after terminal result and lifecycle handling, acknowledgement or canonical internal absence, claim retirement eligibility handling, status/coordinator convergence, and Worker timing classification, immediately before diagnostic receipt construction and publication. The receipt write is excluded.

The receipt binds:

- `job_id`, `job_kind`, `origin`, `project_id`, and `configuration_hash`;
- external `command_id`, `command`, `authority`, request hash, claim hash, and acknowledgement hash;
- terminal outcome and canonical published-generation presence or absence;
- terminal result schema and hash;
- lifecycle schema and hash;
- Worker launch identity and Worker timing measurement classification.

Internal and automatic jobs use empty strings for all external command, authority, request, claim, and acknowledgement fields. Null or invented placeholders are not valid canonical absence.

## Worker timing classification

Service records exactly one of these diagnostic states:

- `valid`: the Worker receipt is strict, matches the job, source-bound launch, terminal result, outcome, and generation, and its `request_sha256` exactly matches the same stable byte snapshot that passed strict canonical per-job request decoding;
- `not_applicable`: no Worker launch occurred, and every Worker-only field is canonically absent;
- `invalid`: a launch occurred but timing is unavailable or unusable, with exactly one stable reason: `worker_timing_missing`, `worker_timing_malformed`, or `worker_timing_identity_mismatch`.

Classification never changes a production terminal outcome. A recovered Service process does not synthesize time for an interval it did not observe. It may leave Service timing absent while preserving an accepted Worker result and lifecycle convergence.

A missing, unreadable, or malformed canonical per-job request makes the nested measurement `invalid` with `worker_timing_malformed`. A request whose canonical SHA-256, job identity, launch identity, or schema differs from the Worker receipt makes it `invalid` with `worker_timing_identity_mismatch`. These diagnostic failures do not alter result, lifecycle, generation, publication, acknowledgement, claim retirement, recovery, cancellation, or rollback behavior.

## Isolation from operation metrics

Existing Stable Reader byte/read timers, Provider execution/read/bridge timers, Aggregator operation and transaction counters, heartbeat writes, queue observations, Parser concurrency, and process uptime remain unchanged. They overlap one another and may overlap phase wall time. Project Service `elapsed_ms` remains process uptime and is not Index Job duration.

The Full Rebuild stop budget is separate from these diagnostic receipts. Its
durable UTC claim origin/deadline is used only to establish remaining duration
at handoff or recovery. Service and Worker then use independent process-local
monotonic clocks for enforcement, just as timing receipts use independent clocks
for observation. Neither raw clock can be compared across processes, phase
timing cannot extend the stop deadline, and `600s`/`300s` performance targets do
not become cancellation thresholds.

## TASK-097 candidate operation attribution addendum — 2026-10-15

New candidate-cost receipts use `resdb-candidate-cost-diagnostics-v2`. Historical
v1 receipts are immutable; no migration or compatibility reader is required in
this development phase. The existing four route totals and fourteen operation
aggregates retain their names, boundaries and nested interpretation. The fixed
`phase_attribution` object uses `resdb-candidate-phase-attribution-v1`, four
ordered count/Stopwatch-tick/microsecond aggregates, and no resource payloads:

- `ordinary_yaml_provider_core`: the production provider `Execute` interval,
  including its reader, fact construction and diagnostic callbacks, minus only
  this attempt's nested bridge callback ticks before unit conversion. It is
  elapsed time excluding bridge callbacks, not pure CPU time or read-exclusive
  YAML parsing time.
- `ordinary_yaml_bridge_publication`: all ordinary bridge acceptance intervals,
  including conversion, validation, synchronous Aggregator publication and wait,
  and deferred completion/failure publication. It excludes identity/meta work.
- `ordinary_yaml_bridge_synchronous_wait`: the blocking `GetResult` interval
  only when an ordinary bridge publication task is incomplete. It includes
  scheduler resumption, is nested in bridge publication, and is not the existing
  Aggregator queue-only backpressure interval. Already-completed tasks add no
  wait. Failed/cancelled incomplete tasks retain their elapsed wait.
- `ordinary_yaml_identity_meta_finalization`: the whole existing identity/meta
  finalization method, including source seal, correctness checks, identity/meta
  publications and their waits. Failed/cancelled attempts retain entered scopes.

Each parser attempt owns its bridge subtraction; global counters from parallel
parsers are never subtracted. All four totals accumulate across attempts and may
overlap other operations and wall time. The literal timing-semantics field
prohibits summing parallel or nested totals as independent wall-time phases.
Disabled collection marks the fixed zero counters `unmeasured`, not measured
zero. Partial terminal outcome remains authoritative through the parent receipt.

Instrumentation uses four fixed shared count/tick pairs, constant-size
attempt-local scopes and one optional wait accumulator per attempt. It performs
no payload copying, per-resource retention, periodic writes or new I/O. Clock
reads and counter updates are additional overhead; generated enabled/disabled
observations are advisory, not a real-project performance or one-percent proof.
The existing 65,536-byte canonical UTF-8 receipt bound, owned terminal-only write,
result digest binding and best-effort diagnostic failure isolation remain in
force. Provider, bridge, finalization and queue exceptions/cancellation propagate
unchanged. No route, concurrency, batching, transaction, cleanup, publication,
memory or stop-budget policy changes are authorized by this schema.

## TASK-099 Manifest preparation attribution addendum — 2026-10-15

New candidate receipts use `resdb-candidate-cost-diagnostics-v3`, adding the fixed
`manifest_preparation` object, `resdb-manifest-preparation-cost-v1`. Historical
v1/v2 evidence is immutable; no migration or compatibility reader is introduced.
TASK-097's four ordinary-route aggregates and all existing operation, provider,
Aggregator and Worker phase boundaries keep their meanings.

One measurement belongs to the initial candidate's actual `Publish()` invocation
in `SourceEpochProductionWorkerSession.BuildInitialCandidateAsync`. It consumes
the same lazy scanner (and the same reused zero-content v2 Inventory). Its four
ordered spans carry `entered`, `completed`, `count`, Stopwatch ticks and independently
truncated microseconds. A measured unentered span is zero with both flags false;
an entered interrupted span keeps elapsed ticks and `completed=false`. Disabled
collection marks every span `unmeasured`, unentered and zero, without clock reads.
A missing session is likewise unmeasured, never measured zero work. A session
which fails before `Publish()` has measured but unentered preparation spans.

- `preparation_total`: entry to `Publish()` through its exit, including a throwing
  exit. Count is one on entry. This interval is nested in candidate build and must
  not be added to candidate build as independent wall time.
- `collection_classification_meta`: time inside source `GetEnumerator`, each
  `MoveNext` and `Current`, and iterator disposal. Includes scanner classification,
  the existing single meta parse/projection and source identity/stability checks.
  Count is successfully yielded Manifest records, not read calls or raw Inventory
  entries. Completion requires exhaustion and successful disposal; validation may
  interrupt collection after a yield. Empty exhausted input is entered/completed
  with count zero. Iterator construction before `Publish()` remains outside.
- `sorting_persistence`: the interval from preparation entry to the existing
  `Open()` boundary, minus only this invocation's nested collection ticks, using
  the same clock before conversion. Includes argument/scope/ownership checks,
  setup, record validation, JSON encoding, bounded external sorting and merging,
  intermediate/final file work, identity-index construction, hashes and descriptor
  work. Count is one on preparation entry. Completes when `Open()` is entered.
- `readback_validation`: exactly the existing `Open()` and call/return overhead,
  through preparation scope disposal. Count is one when entered, completion follows
  successful `Open()`. Includes existing descriptor/payload/hash/order/global
  identity/count validation. Earlier failures leave this span unentered.

These boundaries partition preparation ticks exactly; separately rounded
microseconds may differ by up to two microseconds in the component sum. Wrapper
bookkeeping, clock/counter overhead and inter-call gaps are charged to exclusive
sorting/persistence or the stated readback tail, not asserted to be pure sorting
CPU time. Pre-call aggregator setup and post-call resolver/route setup are outside
this total. No global counter subtraction, second enumeration, source/meta read,
retained resource payload, queue, concurrency or scheduling change is introduced.
The collector uses four fixed spans and one iterator wrapper. Per-iterator-step
clock reads and counters cost time; generated enabled/disabled elapsed/allocation
observations are advisory and do not prove representative-project overhead.

Existing result/job/launch digest binding, strict canonical bounded 65,536-byte
codec and terminal-only best-effort publication remain mandatory. Failure and
cancellation preserve partial spans when the terminal diagnostic path is usable;
diagnostic failure cannot replace the initiating result, publication or cleanup.
