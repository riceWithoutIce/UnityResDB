# Unity YAML Automatic Document-Range Parallelism v4 Contract

Status: generated implementation, calibration, and the representative entry
contract are complete. The one authorized representative attempt rejected the
reviewed Scene profile during bounded planning. No production activation,
retry, or Provider expansion is approved.

Contract identity:

```text
unity-yaml-document-range-parallelism/v4
```

## 1. Decision and predecessor boundary

The first three document-range experiments remain frozen evidence:

- v1 rejected a complete sequential boundary index before Parser start;
- v2 rejected a shared runtime range queue and single Aggregator path; and
- v3 proved four independent Parser data paths and deterministic post-join
  reduction, but its one authorized representative attempt rejected the fixed
  four-worker configuration at the shared deadline. Its later generated-only
  closure pass proves the isolated architecture, not representative
  performance or production readiness.

Version 4 evaluates a new, separately versioned policy:

> A stable eligible Unity YAML source is divided near absolute byte targets at
> complete document boundaries. Every final range owns exactly one independent
> worker and one independent Parser. The final range count, rather than a
> configured worker count, determines concurrency after capacity and resource
> admission.

Version 4 does not reinterpret or reopen a v1, v2, or v3 marker. Generated
implementation, generated calibration, the representative entry contract, the
one-shot representative result, production activation, and later Provider
expansion remain separate gates.

## 2. Core invariants

The implementation must preserve all of these invariants:

```text
1 range = 1 worker = 1 Parser
worker_count = parser_count = final_range_count
final_range_count <= 32
```

- `range` in this invariant means one final planned complete-document range.
- `worker_count` and `parser_count` are not configuration fields.
- Source percentages never define a range boundary.
- `ceil(source_length_bytes / target_range_bytes)` is a planning estimate only.
- The final count is derived from the locked source length, the active profile,
  and complete Unity YAML document boundaries.
- A short final range is valid. The planner does not pad it, split a document,
  or rebalance bytes across a document boundary merely to equalize workers.
- Every final range appears exactly once and covers one contiguous half-open
  byte interval. All ranges together cover `[0, source_length_bytes)` with no
  gap, overlap, or duplicate.
- The range plan is immutable after admission. Any identity change is a
  terminal `parallel_plan_identity_changed` failure.

The absolute structural lane limit is `32`. It is an engine safety invariant,
not a user setting, profile value, command-line option, or machine-specific
override.

## 3. Versioned profile shape

The v4 profile controls workload size and bounded resources, not concurrency
cardinality. Candidate input is machine-checkable through
[the v4 profile JSON Schema](unity-yaml-document-range-profile-v4.schema.json)
and must represent:

```text
contract_id
profile_id
profile_version
enabled
target_range_bytes
boundary_search_before_bytes
boundary_search_after_bytes
small_tail_bytes
maximum_merged_range_bytes
deadline_milliseconds
maximum_process_working_set_bytes
maximum_session_spill_bytes
worker_batch_target_bytes
worker_batch_item_limit
per_lane_memory_reservation_bytes
coordinator_memory_reservation_bytes
integrity_memory_reservation_bytes
reduction_memory_reservation_bytes
provider_profiles[].provider_kind
provider_profiles[].enabled
provider_profiles[].parallel_activation_threshold_bytes
```

`configuration_hash` and `profile_epoch` are derived active-profile metadata.
They are not accepted as candidate fields. The hash is lowercase SHA-256 over
the complete normalized candidate JSON, including ordinally sorted Provider
entries. The epoch advances only when a distinct validated candidate is
atomically promoted; a semantic no-op preserves it.

For one `profile_id`, changed canonical content must use a strictly greater
`profile_version`. Reusing or lowering the version with a different hash returns
`parallel_profile_invalid` and preserves the active profile and epoch. A
byte-order-only or Provider-order-only difference normalizes to the same hash
and is an unchanged no-op.

`provider_profiles` is serialized as a bounded array but has semantic map
behavior keyed by `provider_kind`. Duplicate kinds are invalid, and canonical
serialization sorts entries by ordinal Provider kind before hashing.

Every byte, count, and duration value is an absolute positive integer with an
explicit unit. The schema must reject percentages, automatic values, negative
or zero budgets, unrecognized fields, and any `worker_count`, `parser_count`,
or configurable lane-cap field. `deadline_milliseconds` has an engine-owned,
non-configurable maximum of 600000. An above-ceiling value is invalid rather
than clamped or redirected to another Parser route.

Cross-field validation must prove that boundary windows, small-tail handling,
maximum merged range size, batch limits, deadline, Working Set, spill, and
reservation formulas can produce a bounded plan. A malformed, incompatible,
or out-of-range candidate profile returns `parallel_profile_invalid` before a
new profile epoch or Parser attempt begins.

Configuration uses candidate/active semantics:

1. Parse and validate a candidate without changing the active profile.
2. Produce its canonical configuration hash.
3. Atomically promote it only after every schema and semantic check passes.
4. Preserve the previous active profile when validation or promotion fails.

A rejected update does not mutate a running attempt, retry the current source,
or rerun it under either the rejected candidate or the preserved active
profile. A later explicit maintenance decision may schedule new work through
the ordinary control contract.

The initial numeric values are intentionally not defined here. They require
the generated-only calibration in section 14 and a separately reviewed profile
identity.

## 4. Provider admission filter

The engine is generic, but activation is Provider-specific and fail-closed.
Parallel admission requires all of the following:

```text
engine profile is active and enabled
Provider capability supports document-range parallelism
Provider profile is present and enabled
stable source length >= Provider activation threshold
source is classified as structured text Unity YAML
source and meta identity admission succeeded
```

Extension text alone is insufficient. Provider routing, the reviewed
capability registry, stable source/meta identity, and a bounded Unity YAML
prefix/envelope check establish the candidate classification. Complete strict
UTF-8 and envelope validity remain concurrent integrity and commit conditions;
admission must not perform a complete validation read.

The initial capability matrix is:

| Provider kind | v4 state | Decision |
| --- | --- | --- |
| `unity_yaml_scene` | First implementation candidate | May be enabled only by an accepted calibrated profile. |
| `unity_yaml_prefab` | Reserved and disabled | Next independent evidence candidate; Scene evidence cannot activate it. |
| `unity_yaml_material`, `unity_yaml_asset`, `unity_yaml_animation`, `unity_yaml_controller` | Disabled | Requires separate eligibility and workload evidence. |
| `identity_code`, `identity_shader` | Unsupported | They do not enter the Unity YAML source Provider. |
| `opaque_binary`, `unknown` | Unsupported | Unknown capabilities default deny. |

The initial registry identity is
`unity-yaml-document-range-provider-capabilities-v1`. The ordinary route is
selected first. The capability filter then evaluates, in order: capability,
active engine profile, Provider profile, source/meta identity, exact absolute
threshold, and bounded prefix classification. Equality with
`parallel_activation_threshold_bytes` passes the size gate. Any earlier
rejection performs no later prefix inspection.

The prefix classifier accepts at most 4096 bytes and requires the exact Unity
YAML 1.1 directive, Unity tag directive, and first valid `!u!` class/anchor
envelope, with LF or CRLF and an optional UTF-8 BOM. This is only an admission
classification; complete strict UTF-8, all document envelopes, and semantic
validity remain concurrent integrity and commit gates.

Admission receipts expose no logical path, source hash, or source content. They
record Provider kind and capability state, ordinary route category, decision
and reason, source/meta/pair identity gate results, stable length and threshold,
examined prefix bytes and prefix classification reason, configuration hash and
epoch, and zero Parser/source-attempt/fallback counters. Initial reason codes
are:

```text
provider_capability_denied
parallel_profile_inactive
parallel_profile_disabled
parallel_provider_profile_missing
parallel_provider_profile_disabled
source_meta_identity_not_admitted
source_below_activation_threshold
source_classification_rejected
parallel_admitted
```

An admitted result includes an immutable
`fail_closed_without_parser_fallback` disposition bound to the active
contract and capability-registry identities, configuration hash, profile epoch,
Provider kind, stable length, threshold, and the admission-validated first
document start. It authorizes only later range planning under that identity; it
does not start a Parser, create a worker, activate a production profile, or run
a source.

A source rejected by this filter follows the previously selected ordinary
Provider route because no v4 attempt was admitted. This selection is not a
runtime fallback. Once a v4 attempt is admitted, failure cannot switch that
source to the ordinary Parser path, another Parser, manual mode, a smaller
range target, or a different profile.

## 5. Source immutability and range planning

The source and its `.meta` sidecar are immutable inputs.

- Open every source and meta handle read-only with reviewed sharing semantics.
- Lock source length, timestamp, strong handle identity, current path identity,
  and meta identity before range admission.
- Never rewrite, truncate, rename, reserialize, import, or modify the source or
  meta.
- Never create a source mirror, copied source, or temporary YAML fragment.
- Keep reports, staging, receipts, and spill under project-local generated
  storage.
- Revalidate source and meta identity before commit. Drift commits zero Facts.

Planning begins from absolute byte targets `k * target_range_bytes`. Each
candidate cut is moved only within the configured absolute before/after search
window to a complete Unity YAML document boundary. Small-tail merge and maximum
merged-range rules are deterministic profile rules. They cannot use source
percentages or observed worker timing.

Candidate ordinals start at one and continue through
`floor((source_length_bytes - 1) / target_range_bytes)`. Every nominal is
calculated directly as `k * target_range_bytes`; a previous selected cut never
changes a later nominal. Candidate document starts are limited to the inclusive
absolute interval:

```text
[nominal - boundary_search_before_bytes,
 min(source_length_bytes - 1, nominal + boundary_search_after_bytes)]
```

The planner accepts only exact reviewed Unity document header lines at physical
line start. It selects the eligible start with the smallest absolute distance
from the nominal; a tie selects the lower byte offset. The first document start
already validated by admission is part of the directive-owning first range and
is never eligible as a cut. Every later selected cut must be greater than the
previous cut and must keep the resulting range within
`maximum_merged_range_bytes`; otherwise that nominal has no legal boundary.

A final tail at or below `small_tail_bytes` is merged with the preceding range
only when the combined interval is at or below
`maximum_merged_range_bytes`. Otherwise the short tail remains an explicit
final range. All final ranges, including an independently retained tail, must
remain positive and at or below the maximum merged-range limit.

Each probe may read one byte before the candidate interval to establish
physical-line start and at most the reviewed maximum header length plus its line
ending beyond the interval. Guard bytes never become candidate offsets. Probe
buffers are fixed engine resources and are released on success, failure, and
cancellation. Planning rejects before a read that would make the union of its
probe reads cover the complete source; admission's bounded prefix remains a
separate classification read.

Planning may perform bounded local probes but cannot read the complete source
before Parser start. Logical planning bytes, including repeated or overlapping
probe bytes, are measured separately.

After boundary and tail handling, the coordinator freezes:

- every half-open byte interval in canonical order;
- local document starts known from bounded probes;
- the final range count;
- the source and meta strong identities;
- the active configuration hash and engine binary hash; and
- a canonical `plan_identity` over those values.

No worker, integrity lane, reducer, retry path, or control request may change
the plan. Failure to find a legal complete-document plan inside the active
absolute limits returns `parallel_range_plan_failed`. It does not cut through a
document, widen the search window, exceed the merged-range limit, or select a
serial fallback.

The generated planning receipt records the absolute nominals, configured
windows, selected offsets, applied tail decisions, logical and unique probe
bytes, maximum single-probe bytes, final intervals, derived worker/Parser
counts, profile and binary identities, and `plan_identity`. It records no
logical path, source content, or source/meta identity value. Planning starts
zero workers and zero Parsers and creates zero source copies or YAML fragments.
It may therefore freeze a 33-range plan; the following capacity gate, rather
than the planner, returns `parallel_capacity_exceeded`.

## 6. Capacity and resource admission

Only one large parallel session may own admission in a process. A second
candidate returns `parallel_session_busy`; it does not wait in an unbounded
queue or start another coordinator.

Capacity is checked against the final plan:

```text
N = final_range_count
if N > 32: parallel_capacity_exceeded
```

The engine must never silently clamp `N`, combine legal ranges solely to fit
the cap, start only a subset, change `target_range_bytes`, or fall back to the
ordinary Parser. This preserves the meaning of the selected profile.

After capacity succeeds and before any Parser starts, the coordinator performs
one all-or-zero resource admission for:

- `N` worker execution contexts, source handles, Parsers, Providers, buffers,
  local batches, spill ledgers, and cancellation registrations;
- the integrity lane and its independent source handle and buffers;
- coordinator, plan, telemetry, join, and reduction state;
- the complete logical memory reservation calculated from the reviewed
  per-lane and shared formulas;
- Working Set headroom, session spill capacity, deadline ownership, and
  generated-storage availability; and
- every cleanup registration required to reverse the admission.

Logical budget reservation is not evidence that the operating system has
physically committed memory. Buffers must be bounded or preallocated where
practical, and runtime Working Set remains an independent hard gate.

The initial capacity-admission slice uses this exact checked arithmetic:

```text
lane_reservation_bytes = N * per_lane_memory_reservation_bytes
shared_reservation_bytes = coordinator_memory_reservation_bytes
                         + integrity_memory_reservation_bytes
                         + reduction_memory_reservation_bytes
total_logical_reservation_bytes = lane_reservation_bytes
                                + shared_reservation_bytes
projected_working_set_bytes = observed_working_set_bytes
                            + total_logical_reservation_bytes
```

Admission requires `projected_working_set_bytes <=
maximum_process_working_set_bytes` and generated-storage availability at least
`maximum_session_spill_bytes`. Worker and integrity buffers are independently
allocated and bounded by fixed 64 KiB engine maxima; a smaller applicable
profile reservation lowers the corresponding buffer size. The complete session
spill reservation is divided deterministically across worker-local ledgers by
quotient and lower-index remainder. These formulas prove bounded ownership;
they are not calibrated production values or evidence of physical memory or
disk commitment.

Each worker-local ledger retains a terminal snapshot of its immutable budget,
attempted and successful reservation bytes, actual written bytes, corresponding
item counts, failed reservation count, and exhausted state. The snapshot is
available after join/dispose even when the worker produced no range result. A
reservation beyond the local share returns
`parallel_spill_capacity_exceeded`; Provider and worker boundaries preserve
that initiating code instead of collapsing it to `io_error` or a generic
worker failure.

Admission also observes the runtime GC process-memory limit and requires
`maximum_process_working_set_bytes <= available_process_memory_bytes`. A
missing, non-positive, or smaller process-memory limit returns
`parallel_resource_admission_failed` before any worker context is constructed.
The observed limit is engine-owned environment state, not a profile field; the
runtime cannot replace it with a profile value, silently reduce lane count, or
select another Parser route.

An unavailable budget or resource returns
`parallel_resource_admission_failed`. Partial admission is rolled back before
return. No Parser starts, the old active generation remains queryable, the
source failure is visible in freshness/coverage, and there is no automatic
retry, profile mutation, or mode change.

## 7. Ready barrier and one-shot start gate

Every worker context must be fully constructed and enter `ready` before the
coordinator releases one one-shot start gate. Readiness includes its immutable
range, independent source handle, Parser, Provider, buffers, local result
ownership, spill ledger, cancellation registration, and terminal receipt slot.
The integrity context must also be ready before release.

The initial slice gives every worker and the integrity lane its own
`LongRunning` task and independently opened read handle. Each handle must match
the locked strong identity before that context can become ready. The shared gate
and cancellation/deadline signal are control-plane ownership only; the lane view
passed after release contains only lane-local resources.

If any context fails to reach ready:

- return `parallel_worker_start_failed` with the initiating failure retained;
- start zero Parsers;
- never release the start gate;
- cancel and join every created context; and
- release every admission reservation and generated artifact.

After one atomic gate release, each worker parses only its own range. The
Parser data paths contain no shared runtime range queue, work stealing,
Aggregator, Parser, Provider, source stream, mutable buffer, batch, spill file,
lock, semaphore, peer signal, or peer-completion wait. A worker cannot consume,
drain, mutate, or publish another worker's output.

The post-release control plane is limited to immutable request/plan data, one
shared deadline and cancellation signal, bounded atomic telemetry, root-failure
capture, and the coordinator's final join. Operating-system scheduling and
storage contention are measured environmental effects, not software
coordination between Parser lanes.

## 8. Worker ownership

Each final range owns one worker for the complete attempt lifetime. Each worker
owns:

- exactly one immutable byte interval;
- one independently opened source handle matching the locked identity;
- one range reader and bounded buffer set;
- one independent Parser and Provider instance;
- worker-local Facts, diagnostics, batches, and canonical digest state;
- worker-local bounded spill and generated paths; and
- one resource ledger and one terminal receipt.

A worker never receives a second range. There is no dynamic reassignment,
worklist, shared queue, work stealing, or replacement worker after start.
Document boundaries can make ranges unequal, especially the final range. That
imbalance is expected evidence and is not corrected by violating document
integrity.

Every acquired resource is registered before use. Success, failure,
cancellation, timeout, and startup failure all close handles, dispose Parser
and Provider instances, release buffers and registrations, finalize or remove
spill, and balance the worker ledger.

## 9. Independent integrity lane

The first v4 implementation retains one independent concurrent integrity lane.
It owns a complete sequential read that:

- computes the authoritative standard SHA-256;
- validates strict UTF-8 and the complete Unity YAML envelope;
- counts every document and physical line; and
- produces the global document and physical-line base for each final range.

It does not consume Parser output, share a Parser source stream, publish bytes
through a shared ordered hasher, or block a worker on progressive coordinate
publication. Workers retain local coordinates while parsing. Global coordinate
rebase occurs only after every worker and the integrity lane terminate.

No complete integrity read may finish as a prerequisite to Parser start. An
integrity failure cancels the attempt and commits zero Facts.

Reports distinguish logical bytes consumed by:

```text
planning probes
all Parser ranges
the integrity lane
identity and revalidation reads
spill write and replay
```

They report total logical source-read amplification relative to locked source
length. Logical bytes are not mislabeled as physical disk I/O; any available
process or operating-system I/O counters are reported separately.

A worker-composable whole-file digest may be evaluated only as a future,
independent challenger. It cannot replace standard SHA-256 or the integrity
lane under the first v4 profile.

## 10. Join, deterministic reduction, and commit

The coordinator performs one final join over every created worker and the
integrity task. Reduction cannot begin while any child remains running.

Reduction processes terminal range artifacts in canonical byte order,
independent of worker start, scheduling, or completion order. It verifies:

- plan identity and active configuration identity did not change;
- every planned range produced exactly one matching terminal receipt;
- byte intervals cover the complete source exactly once;
- every worker consumed its complete assigned interval;
- local document and physical-line coordinates rebase to the integrity bases;
- summed document counts equal the independent integrity count;
- Fact, Evidence, diagnostic, batch, and spill counts and digests match;
- the authoritative standard SHA-256 matches any independently locked source
  digest supplied by a representative-sample entry;
- source and meta identity still match admission; and
- all resource ledgers are balanced or have registered cleanup work.

The reducer emits one deterministic whole-file result containing complete
Facts, Evidence, diagnostics, global coordinates, integrity, and range
receipts. No partial worker result is queryable or publishable.

Commit is all-or-zero. It occurs only after reduction, identity revalidation,
resource checks, and staging checks pass. Failure preserves the previous active
generation and commits zero new Facts for the source.

## 11. Failure and rollback semantics

The v4-specific terminal codes include:

| Code | Meaning |
| --- | --- |
| `parallel_profile_invalid` | A candidate profile failed schema or semantic validation before activation. |
| `parallel_session_busy` | Another large parallel session owns process-wide admission. |
| `parallel_range_plan_failed` | Complete-document ranges could not satisfy the active absolute planning limits. |
| `parallel_capacity_exceeded` | The final plan requires more than 32 ranges/workers/Parsers. |
| `parallel_resource_admission_failed` | Required bounded resources or headroom could not be reserved before start. |
| `parallel_worker_start_failed` | A worker or integrity context failed before all contexts reached ready. |
| `parallel_admission_invariant_violation` | Admission ordering or ownership contradicted the contract. |
| `parallel_start_gate_violation` | A Parser started early, the gate released more than once, or a non-ready context ran. |
| `parallel_plan_identity_changed` | The immutable plan, source identity, profile, or binary identity changed after admission. |
| `parallel_worker_execution_failed` | A generated worker lifecycle probe failed after the gate opened. |
| `parallel_integrity_execution_failed` | The independent generated integrity lifecycle probe failed after the gate opened. |
| `parallel_reduction_failed` | The generated reduction lifecycle probe failed after join and before commit. |
| `locked_source_digest_mismatch` | The complete authoritative SHA-256 differed from independently locked representative evidence before commit. |
| `cancelled` | The caller cancelled the attempt. |
| `file_timeout` | The shared complete-file deadline expired. |
| `sibling_cancelled` | A child observed bounded cancellation after another root; this is secondary only. |
| `rollback_incomplete` | One or more owned resources or generated artifacts remained after rollback. |

Existing Parser, Provider, integrity, source/meta drift, cancellation, deadline,
Working Set, spill, staging, and publication failures retain their specific
codes. The first non-cancellation initiating failure remains the primary root
cause. Sibling cancellation and cleanup symptoms cannot replace it.

The admission receipt contains one structured `primary_failure` and an ordered
`secondary_failures` journal. Each entry records a monotonic sequence, code,
message, origin, lifecycle state, and one of `initiating`, `cancellation`, or
`cleanup`. Compatibility `error_code` and `error_message` fields must equal the
structured primary entry. A non-sibling caller cancellation or `file_timeout`
is selected ahead of sibling cancellation when no initiating failure exists.

Rollback records secondary cleanup errors separately. If cleanup is incomplete,
`rollback_incomplete` is always visible; it becomes the primary code only when
there was no earlier initiating failure.

`rollback` and `commit` are separate structured receipt objects. The rollback
receipt records whether rollback was attempted and completed, whether the gate
remained closed, cancellation was signalled, every created task joined,
provisional reduction and staging were discarded, generated artifacts were
removed, zero Facts were committed, and the previous active generation was
preserved. The commit receipt cannot report completion until terminal ownership
is verified as zero.

Every failure path must:

1. close the start gate if it has not been released;
2. signal bounded cancellation when children may be running;
3. join every created child;
4. prevent reduction or discard provisional reduction output;
5. roll back staging and commit zero Facts;
6. remove owned spill and temporary generated artifacts;
7. release session, budget, handle, Parser, task, and registration ownership;
8. verify outstanding resource counts; and
9. expose the failed source through freshness and coverage status while the old
   active generation remains queryable.

There is no automatic retry, serial fallback, Parser fallback, manual-mode
switch, timeout extension, target-size change, lane clamp, or profile repair.

## 12. High-risk observability boundary

Capacity/resource admission and start-gate release are a high-risk concurrency
boundary. The implementation must place one central safety comment immediately
above the function that commits admission and releases the gate. The comment
must preserve this invariant in equivalent wording:

```text
HIGH-RISK INVARIANT: Do not release the Parser start gate until the immutable
plan is within the 32-lane cap, every resource reservation has succeeded, and
every worker plus the integrity context is ready. Any failure must join and
dispose all created contexts, commit zero Facts, and preserve the active
generation.
```

The comment belongs at the single ownership boundary, not copied across worker
code where it can drift.

Each attempt writes a structured admission receipt. It records at least:

- contract, profile, configuration hash, and engine binary hash;
- source class and locked source size without embedding source content;
- target size, planning estimate, final range count, and the fixed lane cap;
- canonical range boundaries and plan identity;
- configured budgets and calculated per-lane/shared reservations;
- ready, started, completed, cancelled, failed, joined, and disposed counts;
- integrity readiness and completion;
- planning, Parser, integrity, identity, spill, and total logical bytes;
- per-worker spill budget, attempted/reserved/written bytes and item counts,
  failed reservation count, exhausted state, and failure origin;
- admission decision, primary error, secondary cleanup errors, and rollback
  result;
- committed Fact count and active-generation preservation result; and
- outstanding handles, Parsers, tasks, buffers, registrations, staging entries,
  and spill files at terminal disposal.

State transitions are monotonic and observable:

```text
created
  -> planned
  -> capacity_checked
  -> resources_reserved
  -> workers_ready
  -> start_gate_released
  -> running
  -> joined
  -> reducing
  -> committed | rollback
  -> disposed
```

A failure may branch to `rollback` from any applicable state, but it cannot skip
required join or disposal work. Impossible transitions, counter contradictions,
plan mutations, double gate release, early Parser start, or nonzero terminal
ownership are invariant failures rather than warnings.

The implementation uses a checked lifecycle tracker rather than appending raw
state labels. Success follows the complete chain through `committed` and never
records `rollback`. A failure joins every created child before entering
`rollback` whenever child tasks exist. `disposed` is legal only after
`committed` or `rollback`.

The terminal ownership receipt reconciles coordinator, worker, and integrity
resource ledgers and separately exposes outstanding handles, Parsers, tasks,
buffers, cancellation registrations, staging entries, spill files, and other
generated artifacts. `success = true` is forbidden when the terminal total is
nonzero. Fault injection may leave a synthetic logical ledger entry to prove
this failure contract, but it must not leak a real handle, task, thread, or
generated file into a later attempt.

## 13. Generated contract and fault injection

Before numeric calibration or Provider activation, generated contract tests
must prove:

- profile schema rejects worker/parser/lane-cap configuration and invalid
  absolute values;
- candidate/active promotion is atomic and preserves the old active profile on
  failure;
- selection is exact below, at, and above each Provider threshold;
- unknown, disabled, opaque, binary, code, and shader routes default deny;
- deterministic planning uses absolute targets and complete documents;
- planning estimates do not replace final range counts;
- one range creates exactly one worker and one Parser;
- final short-range imbalance does not cause padding, reassignment, or stealing;
- `N = 32` can enter resource admission and `N = 33` returns
  `parallel_capacity_exceeded` with zero Parser starts;
- process-wide competing admission returns `parallel_session_busy`;
- every injected resource and readiness failure starts zero Parsers;
- exactly one gate release starts all and only ready Parser contexts;
- all Parser lanes can overlap with no shared data-path queue, semaphore, peer
  wait, Parser, Provider, source stream, buffer, batch, or spill;
- integrity reaches EOF independently while selected workers are delayed;
- planning, Parser, integrity, and total read-amplification counters reconcile;
- deterministic reduction produces complete Fact, diagnostic, document, line,
  byte, and digest parity with the accepted single-stream semantic oracle;
- worker failure, integrity failure, cancellation, deadline, source drift, meta
  drift, plan mutation, spill exhaustion, reduction failure, and staging failure
  commit zero Facts and preserve the initiating root cause;
- injected cleanup failure exposes `rollback_incomplete` without hiding the
  initiating failure; and
- repeated success and clean-rollback failure attempts end with zero outstanding
  resources and no owned spill or staging artifacts; an explicit
  rollback-incomplete fixture must report nonzero logical ownership and failure
  while releasing every real handle, task, thread, spill file, and staging file.

Fault injection must include failures before reservation, during each worker
construction position, immediately before and after gate release, during every
worker lifecycle phase, during integrity, during join/reduction, and during
rollback. Test receipts must make the violated or preserved invariant directly
locatable.

Generated sources and evidence remain below an explicitly selected output
project's `Library/ResDB`. They contain no representative source content and do
not require Unity, AssetDatabase, a consumer checkout, or network access.

The capacity-admission slice is exercised explicitly by suite
`DocumentRangeV4Capacity` in mode
`document-range-v4-capacity-contract`. Its generated reports are written below:

```text
Library/ResDB/reports/unity-yaml-provider-v1/
  document-range-v4/capacity-admission/runs/<run-id>/
```

A passing report decision is
`ready_for_rollback_and_admission_receipt`. This approves only the bounded
admission/start-gate slice. It does not approve the full integrity scan,
deterministic semantic reduction, staging/publication, production profile
activation, or a representative-project run.

The rollback and admission-receipt slice is exercised explicitly by suite
`DocumentRangeV4Rollback` in mode
`document-range-v4-rollback-contract`. Its generated reports are written below:

```text
Library/ResDB/reports/unity-yaml-provider-v1/
  document-range-v4/rollback-admission-receipt/runs/<run-id>/
```

A passing rollback report decision is
`ready_for_document_range_v4_integrity_and_reduction_slice`. The suite proves
the checked lifecycle, structured root/secondary journal, independent
invariant injection, clean success and failure disposal, and the
`rollback_incomplete` ownership gate for generated lifecycle probes. Its
`reducing` and `committed` states are zero-Fact control-boundary probes only.
They do not implement or approve the complete SHA-256/UTF-8/envelope integrity
scan, document and physical-line coordinate rebasing, read-amplification
reconciliation, deterministic semantic reduction, actual staging/publication,
or representative-project acceptance.

The independent integrity and deterministic-reduction slice is exercised by
suite `DocumentRangeV4IntegrityReduction` in mode
`document-range-v4-integrity-reduction-contract`. Its generated reports are
written below:

```text
Library/ResDB/reports/unity-yaml-provider-v1/
  document-range-v4/integrity-reduction/runs/<run-id>/
```

A passing report decision is
`ready_for_document_range_v4_generated_calibration_and_fault_injection`. The
suite proves that the standard sequential SHA-256/strict UTF-8/envelope lane
can reach EOF while selected workers remain delayed, workers consume only
their immutable intervals with local coordinates, and canonical post-join
reduction matches a complete single-stream semantic oracle for byte,
document, physical-line, Fact, Evidence, diagnostic, batch, spill, coordinate,
and digest evidence. Different worker completion orders produce the same
global result.

The generated transaction receipt separates planning, Parser, integrity,
identity/revalidation, spill-write, and spill-replay logical bytes. It reports
logical source-read amplification independently from explicitly unavailable
process/operating-system physical-I/O counters. Source/meta drift, integrity
failure, or reduction failure exposes zero committed Facts, discards any
provisional result, joins and disposes every context, removes owned generated
session artifacts, and preserves the previous active generation. No source
copy or YAML fragment is created. The authoritative digest remains standard
SHA-256; a worker-composable whole-file digest is neither calculated nor used.

This passing decision permits only the following generated calibration and
exhaustive fault-injection stage. It does not select numeric profile values,
activate Scene or any other Provider, implement SQLite staging/publication,
authorize representative-project evidence, or approve production use.

## 14. Calibration gates and open values

The following values remain `OPEN`:

- initial Scene `parallel_activation_threshold_bytes`;
- initial `target_range_bytes`;
- per-lane memory reservation formula and value;
- coordinator, integrity, and reduction reservation formulas and values;
- boundary-search, tail, merged-range, deadline, Working Set, spill, and batch
  values associated with the first profile; and
- the exact generated-only calibration matrix used to select them.

The matrix must vary generated source size, document-size distribution,
document count, reference density, diagnostic density, boundary sparsity,
range count, and injected worker skew. It reports cold and warm wall time,
Parser overlap, process CPU, Working Set, managed allocation, GC/LOH, logical
read amplification, process I/O, spill, cancellation latency, reduction time,
and terminal cleanup.

The first calibration uses immutable matrix identity
`unity-yaml-document-range-calibration-matrix/v1`. It is a pairwise coverage
matrix rather than an unbounded Cartesian product:

| Workload | Generated source | Document layout | Reference/diagnostic shape | Purpose |
| --- | --- | --- | --- | --- |
| `size_uniform` | 2, 4, 8, and 16 MiB | uniform 64 KiB targets | one external reference, no diagnostic, per document | size crossover and range scaling |
| `document_dense` | 8 MiB | uniform 4 KiB targets | one external reference, no diagnostic, per document | document-count pressure |
| `document_sparse` | 8 MiB | alternating 256 and 768 KiB targets | one external reference, no diagnostic, per document | sparse legal boundaries |
| `reference_dense` | 8 MiB | uniform 64 KiB targets | eight external references, no diagnostic, per document | Fact, batch, spill, and reduction pressure |
| `diagnostic_dense` | 8 MiB | uniform 64 KiB targets | one external reference and eight local-only diagnostics per document | diagnostic and spill pressure |
| `alternating_documents` | 12 MiB | repeating 16, 96, 512, and 1024 KiB targets | two external references and two diagnostics per document | nonuniform distribution and worker imbalance |
| `short_tail` | 9 MiB plus 256 KiB | uniform 64 KiB targets with a final short document | visible tail and merge selection |
| `worker_skew` | 8 MiB | uniform 64 KiB targets | one external reference, no diagnostic, per document | deterministic independent-lane delay without work stealing |

The target grid is exactly 1, 2, and 4 MiB. Boundary-search candidates are
exactly 64, 256, and 512 KiB on each side. Tail candidates are exactly 256,
512, and 1024 KiB when smaller than or equal to the target; each merged-range
candidate is the absolute target plus that absolute tail. Batch candidates are
16 KiB/256 items and 64 KiB/1024 items. Specialized workloads run only after
the size grid identifies an eligible target; they cannot be silently removed
because a candidate fails.

Each performance cell runs one first-touch attempt and two immediate warm
attempts for both the v4 candidate and the single-stream oracle. Baseline-first
and v4-first order alternates by workload. The harness does not purge the OS
file cache or claim a hardware-independent cold-cache measurement; reports call
the first attempt `first_touch`, retain the `cold` contract alias, and state
that cache state is uncontrolled. Both routes use the same generated bytes and
complete-file deadline.

All correctness, fault, immutability, and cleanup gates pass before numeric
selection. An eligible target must plan every required workload, keep every
final range within 2 through 32 lanes for parallel cells, retain complete
semantic and coordinate parity, demonstrate at least two overlapping Parser
lanes when more than one range exists, expose no shared data-path wait, and end
with zero real ownership. The initial activation threshold is the smallest
tested `size_uniform` size whose selected target has a warm median wall-time
ratio at or below 0.95 and whose larger tested sizes remain at or below 1.00.
If no such crossover exists, the result is an explicit defer decision and no
profile is proposed.

Among eligible targets, the selected target minimizes the geometric mean warm
wall-time ratio at and above the crossover. A difference within two percent is
a tie and selects the candidate with fewer lanes, lower peak Working Set, and
lower logical read amplification in that order. Boundary/tail candidates then
select the smallest absolute values that plan every specialized workload,
minimize unique probe bytes, and preserve the visible short tail. Batch
candidates select the lowest peak allocation that retains complete batch,
spill, Fact, and diagnostic parity.

The candidate resource values are generated from named formulas and their raw
maxima remain in the report:

- per-lane reservation is the MiB-rounded value of twice the maximum measured
  worker-thread allocation for one range, never below the reader buffer plus
  selected batch target;
- integrity and reduction reservations are the MiB-rounded values of twice
  their maximum measured thread-allocation deltas;
- coordinator reservation is the MiB-rounded value of twice the maximum
  positive residual attempt allocation after the measured lane, integrity, and
  reduction owners, with a one-MiB floor;
- maximum process Working Set is the 64-MiB-rounded sum of the maximum observed
  Working Set and the 32-lane plus shared logical reservation;
- historical v1/v2 proposals used the 16-MiB-rounded value of twice the maximum
  successful spill-write total, with the selected batch target as a floor;
  that total-only rule is rejected for any later profile because it cannot
  bound a skewed worker-local lane; and
- deadline is four times the maximum successful first-touch wall time, rounded
  up to five seconds with a 30-second floor and a non-configurable 600000 ms
  engine maximum; a derived value above that maximum emits no candidate.

Allocation totals are pressure evidence, not retained-memory attribution.
Process I/O is reported only when the operating system exposes per-process
counters. LOH is a post-attempt GC snapshot and cannot claim transient peak
ownership. These limitations remain visible in the machine report and profile
review.

Exhaustive fault injection enumerates every global fault point and every
worker-scoped construction/readiness/execution point for each lane of a
four-range generated plan. Separate cases cover `N = 32`, `N = 33`, session
competition, invalid UTF-8, source drift, meta drift, spill exhaustion,
caller cancellation, deadline, reduction, generated commit/staging failure,
rollback cleanup, and repeated success/clean rollback. Every failure except the
explicit logical `rollback_incomplete` probe must end with zero real handles,
tasks, threads, buffers, spill files, staging files, and committed Facts.

Calibration must compare the v4 candidate with the accepted single-stream
semantic baseline under the same generated inputs and complete-file deadline.
Historical v3 values are evidence points only; they do not become v4 defaults.

A calibration pass may propose one generic immutable profile identity for
review. It does not activate Scene automatically, authorize a representative
run, or prove performance in a consumer environment.

### 14.1 Generated-only review checkpoint

The frozen generated matrix has produced a reviewable result with all 88 fault
cases passing, all 12 size-grid cells retaining their correctness gates, all
9 specialized cells passing, and no calibration gate failure. The selected
review candidate is:

- `target_range_bytes = 4194304`;
- `parallel_activation_threshold_bytes = 16777216` for
  `unity_yaml_scene` only;
- 256 KiB before/after boundary searches, a 256 KiB small tail, and a
  4456448-byte maximum merged range;
- 16 KiB/256-item worker batches;
- 48 MiB per lane, 1 MiB coordinator, 1 MiB integrity, and 4 MiB reduction
  memory reservations;
- a 1664 MiB process Working Set ceiling, 16 MiB session spill ceiling, and
  30-second complete-file deadline; and
- configuration hash
  `390e6e9569006059dbe7ea508eab1e8c1493063bd3bfcbe23c7e241b34e54aa7`.

The generated decision is
`ready_for_document_range_v4_scene_profile_review`. It is not an activation
decision. The candidate payload's `enabled` value is proposed data only: no
tracked runtime profile, Provider capability, Scene routing, publication path,
or fallback policy changes at this checkpoint. No representative source or
Unity execution contributed to the result. Locking the candidate and running
representative Scene acceptance each require a separate explicit decision.

### 14.2 Locked Scene profile and representative entry

The reviewed candidate is now frozen as the machine-checkable profile at:

```text
docs/contracts/profiles/
  unity-yaml-document-range-v4-scene-review-v1.json
```

Its immutable identity is profile `generated-scene-profile-review-v1`, version
`1`, with configuration hash
`390e6e9569006059dbe7ea508eab1e8c1493063bd3bfcbe23c7e241b34e54aa7`.
The representative runner reads this exact profile, validates and promotes it
into a new process-local profile store at epoch `1`, and rejects any semantic
change. That process-local promotion exists only to exercise the accepted v4
components. It does not install a tracked production active profile, change
ordinary routing, publish a generation, or enable another Provider.

The generated entry suite is `DocumentRangeV4RealSample` in mode
`document-range-v4-real-sample-contract`. It uses generated sources only and
must prove strict profile identity, explicit acknowledgement, complete
independent manifest/verification/addendum evidence, deterministic selection
of the largest eligible Scene, atomic attempt-marker ownership, bounded prefix
classification and local planning, one range/worker/Parser ownership, complete
locked SHA-256 verification before commit, zero-commit digest drift, source and
meta immutability, terminal resource balance, and spill cleanup. Its passing
decision is `ready_for_locked_document_range_v4_maximum_scene`.

The formal representative entry is separately explicit and one-shot:

- it requires acknowledgement
  `run_locked_document_range_v4_maximum_scene_once`;
- it selects only the largest locked `unity_yaml_scene` at or above the exact
  Scene threshold, ordering equal sizes by ordinal logical path;
- it claims an atomic profile- and evidence-bound marker before source/meta
  handle acquisition;
- its 30-second complete-file deadline begins before source/meta acquisition;
- before Parser start it reads only the bounded classification prefix and
  bounded local planning probes, never a complete source pre-read;
- it supplies the independently locked source SHA-256 to the integrity lane and
  rejects a mismatch before commit with zero exposed Facts;
- `N > 32`, resource pressure, timeout, drift, integrity failure, reduction
  failure, or incomplete cleanup terminates without lane clamping, retry, or
  ordinary-Parser fallback; and
- source and meta remain read-only, while reports, staging, spill, and the
  attempt marker remain below the selected output project's `Library/ResDB`.

The entry starts neither Unity nor AssetDatabase. A pass from the one-shot
representative run would permit only a separate production-integration review;
a failure rejects this Scene profile without changing existing production or
manual policy.

### 14.3 One-shot representative result

The one authorized representative attempt completed with status `failed` and
decision `reject_document_range_v4_scene_profile`. Evidence identity, profile
identity, source/meta metadata locks, and Provider admission all passed. The
bounded prefix classifier examined 54 bytes and admitted the Scene without a
Parser start.

Planning then rejected at candidate ordinal 38 with
`parallel_range_plan_failed`: the configured 256 KiB before/after window around
that absolute 4 MiB nominal contained no complete Unity YAML document start.
The planner stopped immediately after 38 probes. It reported 19,929,138 logical
and unique probe bytes, one probe-buffer rent and one return, and zero source
copies, YAML fragments, workers, Parsers, source attempts, or fallbacks.

The planning estimate was 470 ranges. Independently, the locked source length
and the 4,456,448-byte maximum merged range require at least 443 positive ranges
for any complete plan, so a successful plan under this profile would still
exceed the immutable 32-lane capacity limit. Boundary sparsity and capacity are
therefore separate profile incompatibilities; widening only the search window
cannot make this profile admissible.

The attempt ended after 375 ms with a 39,206,912-byte internally sampled peak
Working Set and a 42,659,840-byte external peak. Source and meta strong
identities remained stable. No integrity lane, reduction, commit, staging file,
or spill file was created, and the atomic attempt marker remains bound to the
locked configuration hash.

The marker forbids an unchanged retry. Any continuation requires a separately
reviewed profile version and configuration hash, generated evidence that covers
sparse document boundaries and the intended source-size class, and a new
explicit representative authorization. The current Scene profile is not
eligible for production activation.

### 14.4 Scene profile v2 generated calibration

The next accepted implementation slice is the generated-only
[Scene profile v2 calibration contract](unity-yaml-document-range-v4-scene-profile-v2-calibration.md).
It retains the v4 engine, one-range/one-worker/one-Parser invariant, and the
immutable 32-lane limit while expanding generated planning and execution
evidence to absolute 256 MiB through 2047 MiB source classes, sparse complete
document boundaries, and high-density spill/resource workloads.

The slice may produce only a new unpromoted `profile_version = 2` review
candidate and configuration hash. It cannot mutate or retry the rejected
profile, read a representative source, activate Scene, expand another Provider,
or change publication policy. A generated pass still requires separate profile
review and a new explicit representative authorization.

### 14.5 First profile v2 review result

The first completed v2 matrix emitted configuration hash
`b91275f9b3c0e0747babe6bbc92359362c10345ad14824da4df304aaf4c9b8d6`.
Separate review rejected that candidate for locking because its 1008 MiB
per-lane reservation treated cumulative worker allocation churn as simultaneous
residency. Multiplication across 32 lanes produced a 36,171,677,696-byte process
ceiling, above the calibration environment's 34,273,910,784-byte GC process
memory limit, while runtime capacity admission did not independently compare
those limits.

The exact decision and revised formula are recorded in the
[Scene profile v2 review](unity-yaml-document-range-v4-scene-profile-v2-review.md).
The generated correctness and lifecycle evidence remains valid, but the
candidate identity and hash are rejected. No v2 profile is locked, no
representative authorization exists, and the immutable v1 history is unchanged.
A new formal generated run under the revised formula and report schema is
required before another v2 candidate may be reviewed.

### 14.6 Second profile v2 review result

The revised formal matrix completed under report schema
`unity-yaml-document-range-v4-scene-profile-v2-calibration-report-v2` and suite
revision `unity-yaml-document-range-v4-scene-profile-v2-calibration-slice-2`.
It emitted a distinct profile `generated-scene-profile-review-v2`, version `2`,
with configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.

Independent review reproduced the canonical hash and the resource formula. The
candidate reserves 247,463,936 bytes per lane from a two-times peak Working Set
share, retains separate coordinator, integrity, and reduction reservations, and
sets a 10,334,765,056-byte process ceiling. That ceiling is below both the fixed
16 GiB generated-calibration guard and the observed 34,273,910,784-byte GC
process-memory limit. Cumulative worker allocation remains churn telemetry and
is not multiplied as live residency.

The generated matrix passed all staged semantic, performance, storage, fault,
and lifecycle gates through 2047 MiB. The exact evidence and decision
`approve_document_range_v4_scene_profile_v2_candidate_for_locking` are recorded
in the [Scene profile v2 review](unity-yaml-document-range-v4-scene-profile-v2-review.md).
This permits only a separate immutable lock slice. It does not read a
representative source, activate Scene, expand Prefab, change fallback or
publication policy, or alter the v1 profile and one-shot history.

### 14.7 Locked profile v2 and generated entry

The approved candidate is now frozen without semantic changes at:

```text
docs/contracts/profiles/
  unity-yaml-document-range-v4-scene-review-v2.json
```

The current lock accepts only profile `generated-scene-profile-review-v2`,
version `2`, and configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.
The v1 profile remains tracked historical evidence but is not accepted by the
current lock.

The generated entry contract uses suite revision
`unity-yaml-document-range-v4-real-sample-entry-contract-slice-2` and passes
6/6 fixtures. Its decision is
`ready_for_locked_document_range_v4_profile_v2_maximum_scene`; this means only
that the exact lock and generated entry path are ready for a separately
authorized representative attempt. Maximum Scene execution remains false.

The formal runner requires an explicit expected configuration hash and uses a
new atomic marker whose filename contains profile version `2` and the complete
configuration hash. The marker uses schema
`unity-yaml-document-range-v4-locked-attempt-v2`. The consumed v1
`locked-attempt.json` remains untouched and cannot block, authorize, or be
reused by v2. Before any representative source is opened, advance notice and
new authorization must name the exact v2 identity and hash.

### 14.8 Profile v2 one-shot representative result

The single authorized v2 representative attempt completed with status `failed`
and decision `reject_document_range_v4_scene_profile_v2`. Evidence identity,
source/meta locks, bounded prefix classification, Provider admission, and
planning passed. The planner produced 15 complete-document ranges, and the
one-shot start gate started exactly 15 workers and 15 independent Parsers. The
receipt recorded a maximum of 15 concurrent Parser lanes with zero peer waits
and zero shared data-path queues or locks.

Worker 8 then became the primary failure origin before any range completed. It
reported `io_error` with `The worker-local spill reservation is exhausted.` The
profile's 32 MiB session spill ceiling had been divided deterministically across
the 15 worker-local ledgers. The remaining workers and the integrity lane
observed bounded cancellation, reduction did not run, and zero Facts were
committed.

The failure occurred after 13,722 ms, before the 80-second deadline. Internally
sampled peak Working Set was 444,067,840 bytes and the external guard observed
485,269,504 bytes, both below the 10,334,765,056-byte profile ceiling. These are
partial-attempt measurements and do not prove complete-file performance.

Rollback joined and disposed all 15 workers, balanced every worker, session,
and integrity resource ledger, removed generated artifacts, preserved the
previous active generation, and ended with zero cleanup errors or outstanding
artifacts. Source and meta identities remained stable. The historical v1 marker
is unchanged; the profile/hash-bound v2 marker now prevents an unchanged retry.

The v2 profile is therefore not eligible for production activation. Generated
calibration remains valid only as generated evidence and cannot override the
representative spill failure. The spill ceiling, target range, worker count,
deadline, and memory ceiling cannot be tuned for a retry, and no fallback,
partial publication, Prefab expansion, or manual-policy transition is implied.

Any continuation requires a generated-only spill-capacity and observability
slice, independent review, a new profile version and configuration hash, and a
new explicit representative authorization. That slice must preserve per-lane
attempted/reserved/written spill telemetry on failure, expose a specific
spill-capacity code rather than generic `io_error`, cover density and skew at
representative range sizes and lane counts, and retain the existing no-shared-
data-path and complete rollback invariants. The 32 MiB value cannot be raised
from this single representative result.

The generated-only spill-capacity and observability slice is now implemented
and accepted under the
[spill capacity and observability contract](unity-yaml-document-range-v4-spill-capacity-observability.md).
It preserves per-lane terminal telemetry, returns
`parallel_spill_capacity_exceeded`, passes exact/over-limit tests at
1/4/15/32 lanes, covers separate Fact and diagnostic hot lanes, and validates
one 128 MiB generated range. It also proves that aggregate session demand can
fit while one deterministic lane share still fails. Therefore any new profile
must derive spill from a reviewed successful per-lane maximum and the immutable
32-lane structural limit; the historical total-spill formula cannot be reused.
No replacement profile or representative authorization was produced by this
slice.

### 14.9 Non-adjudicating crossover measurement

The rejected replacement calibrations showed that two warm observations and a
fixed route order were not enough to establish a stable crossover baseline.
The next generated-only step is therefore governed by the independent
[crossover measurement contract](unity-yaml-document-range-v4-crossover-measurement.md).
It measures both existing routes at 256 MiB, 512 MiB, 1 GiB, and 2047 MiB over
low- and high-density generated workloads. Each cell records one first-touch
pair and four balanced warm `AB / BA / BA / AB` pairs.

Ordinary performance regression does not stop or fail that measurement. Only
source/meta mutation, partial commit, cleanup, structural capacity,
resource/storage, the fixed 600000 ms deadline, or invalid telemetry can abort
the matrix. The measurement cannot emit a profile candidate, select an
activation threshold, authorize a representative read, or start an independent
five-Parser experiment.

Generated run `20260805T125507353Z` completed that matrix on clean commit
`18e27cc` with `measurement_completed`: 8/8 cells, 80/80 attempts, 32/32 warm
pairs, exact 2/4/8/16 lanes, zero route/safety/telemetry failures, and empty
corpus after 8/8 source releases. Low/high-density paired medians were
`0.881247/0.840031`, `0.892226/0.835202`, `0.898346/0.878877`, and
`0.947046/0.941209` as source size increased. One 2047 MiB high-density pair
was slower at `1.112576`; the raw sample remains visible and does not invalidate
the non-adjudicating run. The result emits no profile candidate or activation
decision and does not yet authorize a five-Parser experiment.

### 14.10 Controlled four-to-five lane measurement

The crossover matrix changes source size and lane count together and therefore
cannot isolate a four-to-five marginal effect. The subsequent independent
[four-to-five lane measurement contract](unity-yaml-document-range-v4-four-to-five-lane-measurement.md)
holds a 640 MiB generated source and workload fixed inside each pair. Its only
external treatment difference is `target_range_bytes`: 160 MiB produces exact
four-range/worker/Parser execution and 128 MiB produces exact five-range/worker/
Parser execution. Shared boundary, tail, merged-range, batch, spill, deadline,
integrity, reduction, and cleanup contracts remain identical.

Range sizes, one additional worker-local data path, planning probes, scheduling,
Parser overlap, CPU, I/O, memory, spill, reduction input count, and wall time are
measured consequences of that treatment rather than additional experimental
axes. Each workload uses one first-touch `AB` pair and four balanced warm
`AB / BA / BA / AB` pairs. The primary observation is five-lane wall time divided
by four-lane wall time. Performance remains non-adjudicating; only correctness,
safety, cleanup, structural capacity, deadline, storage, and telemetry can stop
the run.

Compact generated contract run `20260806T023902234Z` passed `8/8` on one 20 MiB
same-source fixture. All ten attempts produced exact four- and five-lane plans,
matching maximum Parser concurrency, complete semantic parity, stable source/meta
identity, balanced ownership, and clean generated-source release. It did not
materialize the formal 640 MiB source, read a representative source, start Unity,
or emit a profile candidate.

After the required notification, clean formal run `20260806T024306816Z` on
commit `cf67d7f` completed 2/2 cells, 20/20 attempts, and 8/8 warm pairs with
`measurement_completed`. Exact four/five lane plans and maximum Parser
concurrency, semantic parity, source/meta identity, terminal ownership, storage,
and cleanup all passed. Low- and high-density five/four paired medians were
`1.017763` and `1.016555`; performance remained data rather than a gate.

Low-density median Parser span improved from `3.820680` to `3.041078` seconds,
but complete wall time did not improve. High-density Parser span changed from
`3.189748` to `3.473318` seconds. The fifth planned boundary raised logical
source-read amplification from about `2.30` to `2.40`, while the independent
integrity lane remained about `6.1` seconds. This fixed generated matrix shows
no complete-file gain from five lanes, but it neither establishes four lanes as
a production optimum nor generalizes the result to other source sizes or
workloads. No representative read, Unity operation, candidate, threshold, or
activation occurred. The report hash is
`94cd5398300f18998c5500f6b9a986cdd2412b0980ded364d55989144dfc5cd2`.

The recorded development decision accepts this measurement and retains exact
four-range/worker/Parser execution as the current-version comparison baseline.
Five-or-more-lane optimization is deferred to a later versioned iteration. This
does not create a four-lane engine cap, select a production optimum, activate a
profile, or alter `target_range_bytes` planning, automatic lane derivation, or
the immutable 32-lane safety limit. The separate
[user-settings contract](unity-yaml-document-range-v4-user-settings.md) now
exposes processing mode and activation threshold as standard controls, with
`target_range_bytes` and bounded deadline controls under a collapsed Advanced
section. Direct `worker_count` and `parser_count` controls remain prohibited.
Five-or-more lanes produced by an advanced override retain correctness and
safety support but receive no current-version performance claim.

## 15. Prefab and later Provider expansion

Prefab is the next independent candidate because it is structured Unity YAML,
but it remains disabled in the first Scene profile. Enabling it requires:

- a reviewed Provider capability change;
- a Prefab-specific activation threshold and workload evidence;
- generated semantic, concurrency, resource, cancellation, and cleanup parity;
- a new profile identity and configuration hash; and
- an explicit activation decision.

Scene thresholds, timing, document distributions, or a Scene pass cannot be
copied into Prefab admission without that evidence. Material, asset, animation,
controller, and future structured providers follow the same fail-closed rule.

## 16. Non-goals

This contract does not approve:

- a configurable worker count, Parser count, or lane cap;
- percentage-based range slicing or a cut inside a YAML document;
- source modification, physical splitting, copied YAML, or temporary source
  fragments;
- unlimited threads, silent lane clamping, partial range execution, or worker
  replacement;
- a complete source pre-read before Parser start;
- a shared runtime Parser queue, work stealing, shared Aggregator, shared
  Parser/Provider/stream, or peer wait;
- a worker-composable replacement for standard SHA-256 in the first profile;
- partial Fact publication, reduced integrity, or success with incomplete
  information;
- automatic retry, serial fallback, Parser fallback, manual fallback, timeout
  extension, or profile mutation after admission;
- automatic activation for Prefab or any other Provider kind;
- consumer-specific names, paths, source content, thresholds, overrides, or
  tracked evidence;
- production integration or activation; or
- a representative project run without a separately accepted implementation,
  generated calibration, locked profile, and explicit authorization.
