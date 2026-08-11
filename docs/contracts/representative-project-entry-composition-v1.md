# Representative Project Entry Composition v1 Contract

Status: accepted Acceptance B Stage 4A offline composition contract. This
contract joins one already locked representative dataset with explicit review
inputs and the project-local observed parallel settings. It creates one
sanitized `resdb-representative-project-entry/v1` evidence file. It does not
read project sources, start Unity, start a Service or Worker, run a Parser,
publish a generation, or grant Stage 4 authority.

Contract identity:

```text
resdb-representative-project-entry-composition-request/v1
```

The machine-readable request is defined by
[representative-project-entry-composition-v1.schema.json](representative-project-entry-composition-v1.schema.json).
The generated evidence remains governed by
[Representative Project Entry v1](representative-project-entry-v1.md).

## 1. Authority and observation boundary

Composition is a deterministic evidence operation, not an environmental
inspection or an execution gate. The operator supplies the reviewed project,
checkout, product, runtime, locked execution profile, resource, safety, and
authorization observations. The composer does not invent, refresh, or improve
those claims.

The composer may only:

- read the request and the two files in one previously published dataset;
- read and validate the project-local Project Control configuration and
  parallel-settings handoff used by the production Worker route;
- derive the sanitized dataset and routing projection;
- resolve the same active package-registered production execution profile used
  by request-v3 creation and compute the entry's observed execution-profile hash;
- compute the dataset aggregate lock;
- compute exact required memory/disk and nonnegative remaining headroom;
- add the reviewed freshness duration to `captured_utc`; and
- atomically publish one new `entry.json`.

A successful composition means only that a trustworthy entry file was
created. The separate preflight may still return
`blocked_before_stage_4_canary` for drift, capacity, resources, safety,
freshness, or authorization. Composition never changes a value to make that
preflight ready.

## 2. Project-local ownership

The command accepts one Unity project root and exactly three project-local
paths:

```text
Library/ResDB/reports/representative-project-entry-v1/<capture>/dataset/
Library/ResDB/reports/representative-project-entry-v1/<capture>/<request>.json
Library/ResDB/reports/representative-project-entry-v1/<capture>/entry.json
```

The dataset, request, and output must share the same direct `<capture>` parent.
The dataset directory must contain exactly `manifest.json` and
`records-by-path.jsonl`. Every input and output must remain inside the selected
checkout and cross no reparse point. The output must not already exist and
must differ from the request. Publication uses a same-directory temporary file
and a non-replacing atomic move; failure removes only composer-owned staging.

Neither physical paths nor a consumer identity are stored in the tracked
contract or generated entry. Detailed logical paths and source/meta hashes
remain only in the private dataset JSONL.

## 3. Explicit reviewed request

The request is strict JSON, capped at 1 MiB, with duplicate and unknown
properties rejected. It contains no path or free-form note field. Its
`expected_project_configuration_sha256` binds the exact Project Control
configuration read by the composer. Its `expected_manifest_sha256` binds the
complete `manifest.json` bytes, including the final LF.

The request must explicitly provide:

- opaque locked and observed project/checkout/product/runtime identities;
- the locked settings configuration hash, epoch, and effective-profile hash;
- one positive estimated candidate database size;
- one complete reviewed locked execution profile and its canonical hash;
- instantaneous available memory and disk observations;
- the complete safety observation; and
- the complete Stage 4 authorization observation.

No default is supplied for those values. In particular, the composer never
estimates database size from source bytes, samples machine resources, infers
Editor or Service state, creates an authorization, or raises a Worker limit.

`captured_utc` is the time at which the supplied observations were jointly
reviewed. `freshness_window_seconds` is between 1 and 900. The composer copies
the capture time and computes `expires_utc = captured_utc + window`; it never
resets the capture time to the composition clock.

## 4. Observed settings binding

The composer reads the validated Project Control configuration to obtain the
project identity used by the production settings store. It then calls the same
read-only `LoadOrDefault` settings path used when creating an Index Worker
request. A missing parallel-settings file therefore yields the reviewed
production default; an invalid file fails composition without repair.

The generated entry records the observed settings configuration hash, epoch,
effective-profile hash, activation threshold, target range, and document-range
deadline. The locked counterparts remain exactly those supplied in the
request. Drift is preserved for the preflight; it is never normalized.

Stage 4 entry v1 represents the automatic route only. Observed `off` or
`manual_only` settings fail composition rather than being relabeled as
automatic. The immutable lane limit is 32 and Worker/Parser count and fallback
remain non-configurable.

## 5. Dataset and routing projection

Before projection, the composer verifies:

- the expected manifest SHA-256 and strict manifest shape;
- the exact JSONL filename, byte count, and SHA-256;
- canonical logical-path order and uniqueness;
- every record state, failure-code, and content-lock shape; and
- record-state, Provider bucket, byte-total, and largest-source agreement with
  the manifest.

Only `indexed` records contribute to the generated entry dataset. `invalid_meta`
records remain visible in the private dataset manifest and are verified against
its aggregate, but they do not acquire a guessed GUID or become Worker inputs.
A record is
Provider-capable only when its captured production classification and the
current document-range capability registry both identify an enabled candidate.
The initial candidate remains an indexed Scene. Prefab is reserved-disabled;
other structured, identity-only, binary, and unknown resources remain ordinary.

A Provider-capable file becomes an automatic candidate when:

```text
source_bytes >= parallel_activation_threshold_bytes
```

Its size-only estimate is:

```text
estimated_lane_count = ceil(source_bytes / target_range_bytes)
```

Candidates are grouped by exact estimated lane count. The composer records the
count, total bytes, and largest source for each sorted lane bucket, plus the
maximum lane count and number of files estimated above 32. It does not inspect
a source prefix or YAML boundary and does not run the real planner. An estimate
above 32 remains in the entry so preflight returns
`parallel_capacity_exceeded`; it is not clamped, waved, or rerouted.

The sanitized Provider buckets come from the verified manifest and are sorted
ordinally. `estimated_candidate_database_bytes` comes only from the reviewed
request. The composer then computes the v1 canonical dataset aggregate lock.

## 6. Execution profile and resources

The request carries every field in the reviewed locked execution profile,
including its expected document-range deadline and maximum session spill. The
composer first recomputes that canonical hash and rejects an incoherent request.

The generated entry's execution fields are observations, not copies of those
locked values. The composer resolves the same project-local active binding and
package registry used by production request-v3 creation, and obtains the
observed document-range deadline and maximum session spill from the validated
effective settings profile. It computes the observed canonical entry-profile
hash while retaining the reviewed locked hash. Any difference remains an
`execution_profile_drift` preflight result.

This split is mandatory: for example, while the bootstrap tuple is active, its
4 GiB total-input limit remains 4 GiB in generated evidence even when a reviewed
replacement profile proposes a larger value. The composer cannot activate that
replacement or report it as observed before the production route actually uses
it.

The request and generated entry accept the same `7200000` millisecond ceiling
for full-build target, hard elapsed time, and ordinary YAML timeout as the
production-profile and request-v3 protocols. The document-range deadline keeps
its separate `599999` millisecond ceiling.

The exact resource requirements are:

```text
required_memory = maximum_working_set_bytes
                + minimum_available_memory_bytes

required_disk = max(
  minimum_launch_disk_bytes,
  minimum_runtime_disk_bytes,
  estimated_candidate_database_bytes + maximum_session_spill_bytes)

remaining_headroom = max(0, observed_available_bytes - required_bytes)
```

Checked integer overflow fails composition. Insufficient availability does not
cause a guessed profile or an invalid negative value; it produces zero
remaining headroom so the preflight returns the dedicated memory/disk reason.

## 7. Safety and authorization preservation

Safety and authorization fields are copied byte-for-byte after bounded shape
validation. The composer does not contact Unity, inspect Console, enumerate
processes, query the Service, inspect a generation, or consume approval.

`pending`, `revoked`, expired, or incomplete authorization may be composed so
the preflight can report its stable reason. Likewise false protected-input or
rollback claims and nonzero owned-resource counts remain visible. The composer
must never turn any of them into a passing claim.

## 8. CLI, failures, and validation

The Project Service POC exposes:

```text
representative-compose-entry
  --project-root <Unity project root>
  --dataset <locked dataset directory>
  --request <composition request JSON>
  --entry <new entry JSON>
```

Exit code `0` means one entry was published. Exit code `1` means no trustworthy
entry was published. Console output contains only a stable outcome/code and
never prints paths, identities, hashes, authorization values, dataset totals,
or resource observations. No exit code runs preflight or starts Stage 4.

An internally consistent locked dataset with fewer than 100,000 indexed
resources is valid capture evidence but does not qualify for representative
entry composition. It fails before output staging with
`representative_entry_composition_dataset_below_minimum`; it is not reported as
dataset corruption or `unexpected_failure`.

Contract tests must cover a complete deterministic projection, settings drift,
33-lane retention, Worker input-capacity retention, resource arithmetic,
manifest/JSONL tampering, canonical-order rejection, strict request JSON,
below-minimum classification, same-capture containment, nonreplacement,
staging cleanup, output
sanitization, and confirmation that no project source is opened.
