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

## 9. Non-goals

This contract does not:

- expose raw Worker, Parser, memory, or disk limits as ordinary user settings;
- permit arbitrary project-authored execution profiles;
- activate a profile from MCP or a read-only query;
- authorize a representative source read or full build;
- change document-range user settings; or
- declare `acceptance_pending/v1` production-ready.
