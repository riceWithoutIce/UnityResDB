# Rebuild Measurement Foundation v1

## Purpose

`resdb-rebuild-measurement-v1` is a diagnostic receipt for one terminal Index
Job. It makes existing operation observations comparable without changing the
production result, lifecycle, generation, acknowledgement, claim, cancellation,
rollback, cleanup, retry, or recovery decisions.

The existing `resdb-index-worker-phase-timing-v1` and
`resdb-index-job-timing-v1` receipts remain the only additive wall-time
authorities. Their clocks are independent. Operation durations in this receipt
are overlapping observations and must not be added to either phase total or to
one another.

## Receipt and binding

The receipt is canonical UTF-8 JSON with one trailing LF and is published at
most once below the per-job Worker control root as `<job>.rebuild-measurement.json`.
It is immutable: an identical re-observation is accepted, while a conflicting
observation is rejected. The payload is limited to 64 KiB and rejects unknown,
duplicate, reordered, missing, noncanonical, or unsafe fields through the
existing strict control codec.

The binding contains the receipt `measurement_status` (`valid` or `invalid`)
and a bounded `invalid_reason` when invalid. It also contains the job and job
kind, origin, project/configuration identity, canonical request schema and
SHA-256, claim SHA-256 when applicable, Worker launch identity, terminal
outcome, result schema/SHA-256, lifecycle schema/SHA-256, Worker timing
status/schema/SHA-256, Service timing status/schema/SHA-256, and the published
generation for a published outcome.

Request identity has one source owner per origin. For an external job,
`request_schema` is `resdb-editor-command-v1` and `request_sha256` is
computed from the accepted canonical editor-command bytes; it must equal the
lifecycle request and claim digests. For an internally launched job,
`request_schema` is `resdb-index-worker-request-v3` and `request_sha256` is
computed from the actual canonical per-job Worker request. Internal jobs keep
only the external claim field absent. An internal terminal that did not launch
a Worker uses canonical absence for both request fields.

Before `measurement_status` can be `valid`, the implementation re-reads the
accepted canonical result, lifecycle, Worker timing, and Service timing files,
recomputes each SHA-256 from the actual durable bytes, and cross-checks their
job, request, launch, terminal, generation, and adjacent-artifact identities.
The same source binding is enforced when a valid receipt is published or read.
Failed and cancelled outcomes use canonical absence for a generation.

Invalid reasons are a bounded, stable set covering missing, malformed, or
identity-mismatched request, result, lifecycle, Worker timing, and Service
timing evidence, plus generic measurement invalidity. A missing or rejected
diagnostic artifact changes only `measurement_status`/`invalid_reason`; it does
not alter the already accepted production result or lifecycle outcome.

## Fixed operation groups

Groups are emitted in this exact order:

1. `manifest_metadata`
2. `source_evidence`
3. `ordinary_yaml`
4. `large_yaml`
5. `fact_promotion`
6. `sqlite_publication`
7. `capacity_wait`
8. `epoch_convergence`
9. `cleanup_recovery`

Every group has a status of `observed`, `not_applicable`, or `unavailable` and
bounded non-negative `operation_count`, `logical_bytes`, `actual_read_bytes`,
`wait_count`, `duration_microseconds`, `transaction_count`, `commit_count`,
and `durable_count` values. Non-observed groups use canonical zero values; zero
is a measured value only for an `observed` group. A commit count cannot exceed
its transaction count.

The implementation reuses result-v3 observations only where ownership is
explicit: Stable Reader source/meta reads populate `source_evidence`; ordinary
Provider attempts, source bytes, and execution duration populate `ordinary_yaml`;
the existing v4 attempt summary supplies bounded large-route counts and receipt
bytes; Aggregator writer operations, duration, transactions, and commits
populate `sqlite_publication`; queue high-water and backpressure observations
populate `capacity_wait`; heartbeat updates and durable-write observations are
represented under `cleanup_recovery`. Fact promotion and epoch convergence are
`unavailable` until an exact existing boundary is available. No path, source
content, consumer identity, machine/user identity, process identifier, or log is
stored.

## Collection and publication

Collection is an in-memory, thread-safe aggregate with checked arithmetic and a
monotonic terminal snapshot. It performs no per-record or periodic durable I/O.
The terminal Service diagnostic boundary composes the snapshot only after
terminal production evidence and Service timing publication are attempted, then
performs one best-effort immutable write. Measurement publication failures,
malformed evidence, identity conflicts, and missing timing artifacts invalidate
only performance conclusions; they are never routed into production lifecycle
decisions.

No cross-process clock subtraction is permitted. This receipt does not authorize
a performance claim, an optimization, or a migration of historical evidence.
