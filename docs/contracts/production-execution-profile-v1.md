# Production Execution Profile v1

## 1. Purpose

`resdb-production-execution-profile/v1` binds every production Index Worker to
one reviewed, immutable execution-limit document. It prevents a reviewed entry,
Project Service, and child Worker from describing different limits under the
same profile name.

This contract separates three identities:

1. the package-owned immutable profile document;
2. the project-local active binding; and
3. the full profile snapshot pinned into one Worker request.

Changing a document while retaining its profile ID and version is forbidden.
Increasing a limit requires a new registered tuple and an explicit activation.

## 2. Profile document

A profile document is compact canonical JSON with this identity:

```text
schema = resdb-production-execution-profile-v1
profile_id
profile_version
limits
```

`profile_id` is lowercase ASCII and may contain digits, `_`, and `-` within a
bounded protocol identifier. `profile_version` is a positive integer.

`limits` contains the complete `IndexWorkerLimits` snapshot, including ordinary
Parser concurrency, bounded queue and batch settings, cumulative input and
single-source limits, memory/CPU/disk/database limits, build deadlines,
heartbeat/cancellation windows, and the production artificial-delay value.
The production artificial-delay value must be zero.

The configuration hash is lowercase SHA-256 over the compact UTF-8 profile
document, without BOM or trailing LF. The hash is not a member of the document
it hashes. Property order is the schema order. Numbers are decimal JSON
integers; duplicate, unknown, missing, noncanonical, or unsafe-integer values
are invalid.

## 3. Package-owned registry

The production registry is compiled into the package. A Unity project cannot
register or mutate a profile by placing arbitrary JSON under `Assets`,
`Packages`, `ProjectSettings`, or `Library`.

The registry must:

- resolve an exact `(profile_id, profile_version)` tuple;
- recompute and validate its canonical configuration hash;
- reject duplicate tuples;
- retain every tuple that may still appear in a durable Worker request; and
- return `production_profile_unknown`, `production_profile_invalid`, or
  `production_profile_hash_mismatch` rather than selecting another profile.

The package registry currently contains these immutable tuples:

| Tuple | Configuration SHA-256 | Input | Source | Candidate database | Build target | Hard elapsed |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `acceptance_pending/v1` | `7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043` | 4 GiB | 4 GiB | 4 GiB | 5 min | 5 min |
| `development_validation/v1` | `f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9` | 128 GiB | 4 GiB | 8 GiB | 30 min | 2 h |
| `development_validation/v2` | `7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180` | 128 GiB | 4 GiB | 8 GiB | 30 min | 2 h |

All other limits in `development_validation/v1` are byte-equivalent to the
baseline. In particular, the single-source limit remains 4 GiB and the Working
Set limit remains 2 GiB. The development tuple is registered but not active by
default. Missing generated state still selects `acceptance_pending/v1` at epoch
`0`; registration alone never changes that selection.

Later development or production profiles are new immutable tuples, not edits
to either registered tuple.

## 4. Active binding

The project-local generated binding uses:

```text
schema = resdb-production-execution-profile-active-v1
profile_id
profile_version
configuration_sha256
activation_epoch
```

Its canonical location is:

```text
<unity-project>/Library/ResDB/service/external-v1/execution-profile/active.json
```

The active file ends with exactly one LF and is published through a same-volume
temporary file followed by atomic create or replace. It contains no project
content, machine path, or consumer identity.

When generated state has no active file, the package-declared bootstrap tuple
is active at epoch `0`. This is an explicit bootstrap rule, not a recovery
fallback. If an active file exists, it is authoritative: unknown identity,
invalid canonical JSON, hash mismatch, or registry drift fails closed. The
implementation must not delete or ignore a damaged active file and return to
the bootstrap tuple.

Clearing the complete generated `Library/ResDB` state intentionally starts a
new bootstrap epoch domain. Copying an active binding between projects provides
no authorization to change package code or project configuration.

## 5. Activation gate

Activation is accepted only by the Project Service owner while its lifecycle
snapshot is `idle`. Before publishing a new binding, the activator must prove:

- active Index Worker count is zero;
- the one-Worker launch lock is exclusively available;
- the child Worker lock is exclusively available;
- therefore all Worker-owned Parser lanes and source handles are released; and
- the owned Worker job-staging root contains zero job directories or files.

The activator holds both Worker locks until the binding publication is durable.
This prevents a Worker request from being created across an activation.

The target tuple and hash must resolve before any write. A successful change
increments `activation_epoch` by exactly one. Re-activating the exact active
tuple and hash is an `unchanged` result and does not increment the epoch or
rewrite the file.

Any lifecycle, lock, staging, validation, overflow, I/O, or atomic-publication
failure leaves the previous active binding effective. It returns a stable
reason such as:

```text
production_profile_activation_not_idle
production_profile_activation_busy
production_profile_activation_staging_not_empty
production_profile_activation_failed
```

No failure may clamp a value, select the nearest profile, start cleanup, start
a Worker, or fall back to ordinary parsing.

## 6. Worker request pinning

The production Worker request carries this complete immutable snapshot:

```text
profile_id
profile_version
configuration_sha256
activation_epoch
limits
```

Before source access, both parent and child recompute the profile-document hash,
resolve the exact package registry tuple, and require byte-equivalent limits.
The Worker reads limits only from this pinned snapshot. It does not reread the
active binding during execution.

A later successful activation affects only requests created after activation.
An already-started Worker remains bound to its launch snapshot. Unknown,
damaged, or drifted snapshots fail before source reads and preserve the prior
active generation.

## 7. Composer observation

Representative entry composition resolves the same active binding and package
registry as production request creation. Its observed profile ID, version,
hash, and numeric limits come from that resolved snapshot. User-supplied locked
values remain independent review evidence and may still produce
`execution_profile_drift`.

The Composer cannot activate a profile, edit an active binding, synthesize a
larger value, or report a registered-but-inactive profile as observed.

## 8. Development relaxation policy

During route development, a reviewed profile may increase corpus-scale
admission limits such as:

- `maximum_input_bytes`;
- `maximum_source_bytes`;
- `maximum_candidate_database_bytes`; and
- full-build target and hard elapsed time.

These values test whether the package can complete a representative build; they
are not performance acceptance or a hardware recommendation. In particular,
cumulative input size is not a substitute for peak-memory protection.

Relaxation does not remove:

- the one active Index Worker invariant;
- bounded Parser and document-range lane capacity;
- Working Set, available-memory, disk, and spill guards;
- source immutability and stable-pair checks;
- deadline cancellation and bounded grace;
- staging ownership and complete release; or
- atomic generation publication and rollback preservation.

Observed elapsed time, peak memory, database bytes, and failure reasons are
recorded during the canary. Production limits are calibrated only after the
complete route has produced trustworthy measurements.

`development_validation/v1` applies this policy narrowly: it raises cumulative
input, candidate database, build target, and hard elapsed time only. It does not
raise the single-source limit, Working Set, Parser concurrency, open-attempt,
queue, batch, CPU, disk, heartbeat, cancellation, or artificial-delay bounds.
It is intended only to close and measure the complete development route. It is
not selected automatically. The separate
[Production Execution Profile Activation Command v1 contract](production-execution-profile-activation-command-v1.md)
defines the only current Project Service activation channel. A Unity Window
producer, CLI producer, and MCP producer are not included.

## 9. Adaptive Worker memory policy alignment — 2026-10-14

Status: User-aligned source design; implementation and generated acceptance are
tracked by TASK-094. Not active in installed Runtime or a real project. The
existing registered v1 tuples, hashes, historical requests and results above
remain immutable; this section does not reinterpret TASK-090 Attempt4.

The first candidate policy uses these calibration values:

| Member | Rule |
| --- | --- |
| Launch observation | Project Service observes available physical memory once while creating the immutable launch request, before spawning Worker |
| Effective Worker Working Set ceiling | `min(floor(available_physical_bytes / 4), 2147483648)` bytes |
| System-memory warning | Available physical memory below536870912 bytes; at most one warning observation per run |
| System-memory stop | Available physical memory continuously below268435456 bytes for at least3000 monotonic milliseconds |
| Low-pressure interval reset | A successful observation at or above268435456 bytes clears the current low-pressure interval |

These are first-version calibration parameters, not proof of hardware adequacy,
performance or formal product readiness. Policy parameters belong to a new
immutable registered profile revision. The existing v1 limits and configuration
hashes must not be overwritten to make the new rule appear compatible.

The Service is the single producer of the launch observation and effective
budget. The complete attempt-local budget binds to the selected policy/profile
and request/handoff identity. Worker validates the deterministic arithmetic and
bindings before source access and uses that same effective ceiling for the
whole run. Editor may display this result but does not independently calculate
or override it. Fresh Worker/system observations do not recalculate the budget.
Missing/invalid observations, mismatched budgets or unreadable required probes
remain explicit failures; do not substitute a larger fixed budget.

The ceiling applies to the complete Worker process Working Set, including its
runtime baseline; it is not an additional allocation allowance. If initial
Worker sampling already exceeds the computed ceiling, fail before source access
with a distinct insufficient-memory-budget outcome. Do not clamp the budget
upward, reserve physical RAM, force GC, clear system caches or silently retry.
This is sampled cooperative enforcement, not an OS allocation limit. Existing
bounded parser/queue/batch behavior remains the allocation-control boundary.

One low-memory sample starts the low-pressure interval; subsequent successful
observations below the stop threshold can mature it to the3000ms stop. An
observation at the threshold or above resets it. Use a monotonic clock rather
than UTC differences or accumulated disjoint low periods. Keep the existing
sampling mechanism/250ms profile interval; no busy polling or per-resource
probe is required. The Worker Working Set ceiling remains independently
enforced. Available-memory pressure yields the existing resource-failure
classification and initiating reason when the sustained stop triggers.

Memory evidence is one bounded numeric summary, serialized once with the
terminal result/diagnostic evidence through the existing owned publication
boundary. Its maximum canonical serialized size is4096 UTF-8 bytes. It records
policy identity and thresholds, launch observation/effective budget, first
warning, first/lowest value in the applicable low-pressure interval, recovery
or stop observation, Worker Working Set at stop and measured interval duration.
An absent observation is distinct from a zero value. Retain no per-sample list,
process inventory, raw resource content or per-resource log. Failure diagnostics
must preserve initiating reason when evidence writing or cleanup also fails.

Only declared direct result/status readers required to expose this bounded
summary may change. No broad query schema migration, general health controller,
dynamic concurrency, automatic resumption or new settings UI is included.
Real-project profile activation, release/install and calibration require their
own operational authorization after source/generated acceptance.

### TASK-095 bounded memory-incident evidence addendum — 2026-10-14

This addendum governs the source/generated diagnostic record introduced by
TASK-095. It is observational evidence attached to one existing Full Rebuild v2
attempt; it is not a memory policy, allocation limit, profile activation, or
root-cause claim. The canonical record schema is
`resdb-memory-incident-evidence-v1` and its owned terminal sidecar is written
once at the existing Worker control/evidence boundary after the terminal result
is available. Admission and terminal-postexit observations may be included in
that one record; periodic writes, resource-level histories, and new health or
controller services are out of scope. The record binds the job, command,
Worker launch, profile ID/version/configuration hash, source/binding identity,
handoff hash, result hash, and Editor session identity where available.

Sampling has a monotonic rate limit of one periodic sample per 2,000ms. A fixed
ring retains at most 32 recent samples, together with one baseline, one latest
sample, fixed extrema, sample count, and unavailable count. The canonical UTF-8
serialization is bounded to **32,768 bytes**; serialization or output failure
produces partial/unavailable evidence and never changes a successful result,
terminal failure, cancellation, publication, cleanup, or initiating exception.

The only process roles that may be observed are the bound Unity Editor, Project
Service, and Worker. Each role is identified by its exact PID and process-start
identity captured for this attempt and launch/session; a name lookup, process
inventory, or reused PID is invalid. Working Set and private bytes are separate
nullable values. Process exit, identity mismatch, unsupported access, or probe
error is represented by null values plus an explicit unavailable reason; null is
never interpreted as zero or as proof that a process died.

On Windows, system observations use `GetPerformanceInfo`: available physical
memory, system commit-used, and system commit-limit are page counts converted
to bytes using the reported page size. Remaining commit is derived only when
the counters are valid as `commit_limit_bytes - commit_used_bytes`; pagefile
file size, process virtual memory, and Working Set are not substitutes. Invalid,
overflowed, or unavailable counters remain explicit unavailable evidence.

Service and Worker retain separate monotonic clock domains. The record preserves
the first observed cancellation source, owning stage, and source-domain identity
for each domain. Recognized source values include User Cancel, Editor-close
observation, run-budget expiration, explicit Service shutdown, and Worker
resource-guard cancellation. A linked/local cancellation with no attributable
source is `unknown`. Later signals cannot overwrite the first observation;
simultaneous signals are retained by domain and do not establish a global order
between Service and Worker clocks.

Diagnostic probe, sampling, serialization, and sidecar-write failures are
secondary partial/unavailable evidence. They must not mask or replace the
initiating outcome, trigger cancellation, alter the active generation, or claim
complete evidence. This addendum leaves TASK-094 limits, policy values, profile
tuples and configuration hashes byte-for-byte unchanged, does not rewrite old
requests/results or historical task receipts, and does not change Runtime,
release, installation, activation, Unity, or real-project acceptance gates.

## 10. Non-goals

### TASK-094 source wire revision — 2026-10-14

`development_validation/v2` retains the v1 limits byte-for-byte and adds the
canonical `memory_policy` object: `policy_id=worker_memory_pressure`,
`policy_version=1`, `launch_divisor=4`, `maximum_working_set_bytes=2147483648`,
`warning_available_bytes=536870912`, `stop_available_bytes=268435456`, and
`sustained_low_milliseconds=3000`. The object is omitted on historical v1
documents/snapshots, preserving their hashes. Bootstrap stays v1; registering
v2 never rewrites an existing active binding or authorizes activation.

The Service creates `resdb-worker-memory-budget-v1` once at request construction.
It pins `job_id`, `worker_launch_id`, `generation`, `request_binding_identity`,
profile ID/version/hash/activation epoch, the complete policy,
`launch_available_physical_bytes`, and `effective_working_set_bytes`.
The binding is the Source Epoch binding digest for Full Rebuild and the pinned
plan digest for the ordinary Worker request. Child validates presence, identity,
policy and arithmetic independently. Zero launch memory produces zero budget;
it is not silently raised. Unreadable/invalid Service memory returns
`resource_memory_probe`; forged budget/evidence returns
`worker_memory_binding_invalid`.

The new Full Rebuild handoff/result envelopes are
`resdb-index-worker-fast-handoff-v4` / `full_rebuild_result_v4`, retaining their
coverage, command and result identities. Ordinary launched memory-policy requests
use `resdb-index-worker-request-v4` / `resdb-index-worker-result-v4`.
Historical non-policy envelopes remain unchanged. The in-process route request
is only a route view, not another launch observation or budget producer.

`memory_summary` is `resdb-worker-memory-summary-v1`, at most4096 canonical UTF-8
bytes. It embeds the budget and fixed nullable numeric fields:
`initial_working_set_bytes`, `first_warning_available_bytes`,
`first_warning_milliseconds`, `low_interval_first_available_bytes`,
`low_interval_first_milliseconds`, `low_interval_minimum_available_bytes`,
`recovery_available_bytes`, `recovery_milliseconds`, `stop_available_bytes`,
`stop_milliseconds`, `working_set_at_stop_bytes`, and
`low_interval_duration_milliseconds`. Times are local monotonic milliseconds
since guard startup. A fresh low interval replaces the previous interval fields;
the first warning stays unchanged. Null means unobserved, including an unreadable
stop probe; numeric zero remains an observation. No sample history is retained.

Initial refusal is `resource_memory_budget_insufficient`; later Worker ceiling
pressure is `resource_working_set`; sustained system pressure is
`resource_available_memory`; unreadable Worker sampling is `resource_memory_probe`.
All retain `resource_failure` classification. Terminal codecs, Service recovery,
owned lifecycle/timing readers and the existing failure LastError/UI projection
retain the new envelope/evidence without a query-wire migration. Failure display
includes exact launch/ceiling/threshold/warning/interval/recovery/stop numeric
values. Warning-only success retains complete publication and numeric summary.

This contract does not:

- expose raw Worker, Parser, memory, or disk limits as ordinary user settings;
- permit arbitrary project-authored execution profiles;
- activate a profile from MCP or a read-only query;
- authorize a representative source read or full build;
- change document-range user settings; or
- declare `acceptance_pending/v1` production-ready.
