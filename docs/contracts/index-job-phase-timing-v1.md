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

Controlled terminal paths publish a receipt when diagnostics remain writable. Invalid request input, a hard crash, forced termination, or a diagnostic write failure may leave the receipt absent. Absence never changes the Worker result.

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
