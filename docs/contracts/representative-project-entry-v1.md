# Representative Project Entry v1 Contract

Status: accepted Acceptance B Stage 4A entry contract. This contract freezes a
sanitized, fail-closed preflight for a later representative-project canary. It
does not read a representative source, start Unity, launch an Index Worker,
publish a generation, or grant execution authority by itself.

Contract identity:

```text
resdb-representative-project-entry/v1
```

The machine-readable input is defined by
[representative-project-entry-v1.schema.json](representative-project-entry-v1.schema.json).

## 1. Purpose and authority boundary

The preflight replaces historical AssetDatabase-era Stage 3 assumptions with
evidence for the current external Source Worker route. It answers only whether
one already prepared, sanitized evidence record is eligible to enter the
separately authorized Stage 4 canary.

The harness:

- reads exactly one explicit evidence JSON file;
- validates its product, runtime, settings, dataset, routing, execution,
  resource, rollback, freshness, and authorization bindings;
- writes one bounded JSON result below the selected project's
  `Library/ResDB/reports/representative-project-entry-v1/`; and
- returns either `ready_for_stage_4_canary` or a fail-closed reason set.

It does not enumerate `Assets` or `Packages`, discover a consumer, hash source
files, open a Scene or Prefab, inspect YAML boundaries, call Unity or
AssetDatabase, start a service or Worker, query SQLite, or modify project
configuration. The independently reviewed
[Representative Dataset Manifest v1](representative-dataset-manifest-v1.md)
operation owns read-only source locking. Environment, identity, execution
profile, and authorization capture remain separate inputs.

## 2. Sanitized evidence boundary

The tracked schema and harness contain no consumer name, repository name,
checkout path, source path, source content, source hash, machine name, user
name, process identity, endpoint, or run-specific value. Local evidence binds
the selected project and checkout only through opaque SHA-256 identities.

The evidence record is capped at 1 MiB and accepts no free-form notes or path
fields. Provider and resource classes use bounded symbolic identifiers. Exact
source/meta hashes and paths stay in the separately locked local manifest; the
entry record carries only that manifest's SHA-256 and aggregate counts.

The result contains no input or output path. It records only the evidence file
SHA-256, opaque entry identity, decision, stable reason codes, and fixed check
states. Publishing a result externally requires a separate sanitization pass;
opaque project, checkout, dataset, authorization, and manifest identities are
not copied into tracked documentation or issue comments.

## 3. Identity lock

The evidence binds four identity groups:

1. project and checkout identity hashes;
2. source commit and Package version;
3. runtime version, runtime manifest hash, and Worker request schema; and
4. document-range settings schema, configuration hash, epoch, and effective
   profile hash.

Each drift-sensitive value has independently locked and observed fields. Every
pair must match byte-for-byte. Hashes are lowercase SHA-256 except the source
commit, which may be a lowercase 40- or 64-hex VCS object identity. The Worker
request schema is exactly `resdb-index-worker-request-v3` and the settings
schema is exactly
`unity-yaml-document-range-v4-user-settings-schema/v1`.

Identity equality proves only that the evidence was prepared against its
reviewed inputs. The later canary must bind the same identities into its Worker
request and receipts; the preflight cannot substitute for that runtime check.

## 4. Dataset aggregate lock

The local detailed manifest remains authoritative and private. The entry record
contains a sanitized projection:

- opaque dataset identity and detailed-manifest SHA-256;
- resource, source-byte, meta-byte, largest-source, and estimated candidate
  database totals;
- Provider/resource-class aggregate buckets; and
- the current automatic-route summary plus estimated-lane buckets.

Provider buckets must exactly sum to the dataset totals. The maximum bucket
source size must equal `largest_source_bytes`. Automatic candidates plus
ordinary-route files must equal the resource count. Lane buckets must exactly
sum to the automatic candidate count and record the maximum estimated lane
count and the estimated above-capacity count.

`aggregate_lock_sha256` is SHA-256 over one compact UTF-8 JSON projection with
no BOM or trailing LF. Properties use the schema order shown below. Provider
buckets are sorted ordinally by `provider_kind`, then `resource_class`; lane
buckets are sorted by `estimated_lane_count`.

```json
{
  "dataset_id": "...",
  "manifest_sha256": "...",
  "resource_count": 0,
  "source_bytes": 0,
  "meta_bytes": 0,
  "largest_source_bytes": 0,
  "estimated_candidate_database_bytes": 0,
  "provider_buckets": [],
  "parallel_activation_threshold_bytes": 0,
  "target_range_bytes": 0,
  "provider_capable_file_count": 0,
  "automatic_admission_candidate_count": 0,
  "ordinary_route_file_count": 0,
  "maximum_estimated_lane_count": 0,
  "estimated_capacity_exceeded_file_count": 0,
  "lane_estimate_buckets": []
}
```

Each Provider bucket uses property order
`provider_kind`, `resource_class`, `file_count`, `source_bytes`, `meta_bytes`,
`largest_source_bytes`. Each lane bucket uses
`estimated_lane_count`, `file_count`, `source_bytes`,
`largest_source_bytes`. Integer values are nonnegative JSON integers.

A different target range, activation threshold, aggregate count, lane
distribution, or manifest requires a new aggregate lock. The preflight never
repairs or recomputes a stored lock in place.

## 5. Automatic lane and capacity proof

`target_range_bytes` is the absolute workload target exposed by the reviewed
Advanced setting. It is not a fixed per-Parser byte count. Complete Unity YAML
document boundaries may make final ranges unequal.

The entry evidence records the size-derived estimate only:

```text
estimated_lane_count = ceil(source_length_bytes / target_range_bytes)
```

The estimate supports preflight capacity screening but is not a substitute for
the v4 boundary planner. The later Worker still computes final complete-document
ranges and returns `parallel_capacity_exceeded` if the final count is above the
engine limit.

The immutable capacity semantics remain:

- `hard_lane_limit = 32`;
- one final range owns one Worker and one Parser;
- Worker and Parser count are not user-configurable;
- four lanes are the current comparison baseline, not a forced count;
- five or more lanes remain legal when automatically derived and at most 32;
- neither preflight nor runtime clamps a count, changes the target, creates
  waves, reuses Parsers, or selects the ordinary Parser after v4 admission; and
- any estimated lane above 32 blocks Stage 4 entry with
  `parallel_capacity_exceeded`.

Ordinary Provider scheduling concurrency is recorded separately in the
execution profile. It must not be reported as the v4 range/Worker/Parser count.

## 6. Execution profile and resource headroom

The evidence carries one versioned execution profile. Its locked and observed
configuration hashes must match the SHA-256 of a compact canonical JSON
projection containing, in schema order:

```text
profile_id / profile_version / ordinary_parser_concurrency /
maximum_open_attempts / maximum_input_bytes / maximum_source_bytes /
maximum_working_set_bytes / minimum_available_memory_bytes /
maximum_candidate_database_bytes / maximum_session_spill_bytes /
minimum_launch_disk_bytes / minimum_runtime_disk_bytes /
maximum_worker_cpu_millicores / cpu_sample_window_milliseconds /
full_build_target_milliseconds / maximum_elapsed_milliseconds /
ordinary_yaml_file_timeout_milliseconds /
document_range_deadline_milliseconds /
cancellation_grace_milliseconds
```

The same compact UTF-8, no-BOM, no-trailing-LF rule applies. No numeric value is
hardcoded by this entry contract except protocol/schema bounds and the 32-lane
engine capacity. A reviewed execution profile may evolve independently, but a
drifted profile cannot reuse an earlier entry record.

The full-build target, hard elapsed value, and ordinary YAML timeout each have
a protocol ceiling of `7200000` milliseconds so the entry can represent the
same registered production profile as request-v3. The independently configured
document-range deadline retains its narrower `599999` millisecond ceiling.

Preflight requires:

- source plus meta bytes at or below `maximum_input_bytes`;
- largest source at or below `maximum_source_bytes`;
- estimated candidate database bytes at or below
  `maximum_candidate_database_bytes`;
- the full-build target at or below the hard elapsed limit;
- optional ordinary-file and document-range deadlines at or below the hard
  elapsed limit; and
- a document-range deadline equal to the value bound by the locked settings.

The evidence records instantaneous available and required memory/disk plus the
exact remaining headroom. Required memory must cover both maximum Worker
Working Set and the protected available-memory reserve. Required disk must
cover the larger of the launch/runtime reserve and estimated candidate database
plus maximum session spill. Available minus required must equal the recorded
headroom and must be nonnegative.

These are entry checks, not performance acceptance. CPU, Working Set, disk,
elapsed time, cancellation, and post-drain behavior remain independent runtime
measurements during the later canary.

## 7. Rollback, resource, and freshness baseline

Before entry, the evidence must record:

- read-only source access and unchanged protected inputs;
- the accepted rollback contract and preservation of the prior active state on
  failure;
- no active Worker, Parser, owned source handle, or owned staging entry;
- an Editor that is ready and idle and a Service that is stopped or idle;
- MCP/query behavior that cannot trigger or wait for a build; and
- either no active generation with unavailable freshness, or one
  `valid_complete` active generation with `fresh` query state.

The missing-generation case is valid for an explicit first full build. The
complete-generation case is the baseline for replacement rollback and
old-reader continuity. Other state combinations block entry rather than being
normalized.

## 8. Evidence freshness and execution authorization

Instantaneous evidence is valid for at most 15 minutes. `captured_utc` and
`expires_utc` use whole-second UTC and the preflight evaluation time must fall
inside that closed interval. Expired evidence is not refreshed implicitly.

Authorization is an input, not an output of the harness. `pending`, `revoked`,
or expired authorization produces a blocked result. A ready result requires:

- status `approved` for `stage_4_canary`;
- one lowercase UUID-v4 authorization identity;
- a current authorization interval;
- `single_run = true`;
- explicit large-source read authority; and
- explicit full-build authority.

Approval is consumed by the later orchestration boundary, not by preflight.
Re-running preflight does not create another authorized attempt. Any actual
representative-source read or full build still requires advance notice and the
separately recorded approval represented by this evidence.

## 9. Decision and fail-closed reasons

A successful result is exactly:

```text
ready_for_stage_4_canary
```

All other well-formed outcomes use
`blocked_before_stage_4_canary` plus one or more stable reason codes. Initial
v1 codes include:

| Reason | Meaning |
| --- | --- |
| `entry_evidence_invalid` | JSON, schema, duplicate-property, size, or bounded-value validation failed. |
| `entry_evidence_stale` | The capture interval is invalid, too wide, future-dated, or expired. |
| `identity_drift` | A project, checkout, product, runtime, or settings lock differs from observation. |
| `dataset_aggregate_invalid` | Aggregate arithmetic or bucket structure is inconsistent. |
| `dataset_lock_mismatch` | The canonical aggregate lock does not match. |
| `routing_summary_invalid` | Automatic/ordinary counts or lane summary are inconsistent. |
| `parallel_capacity_exceeded` | At least one estimated lane count is above the immutable limit. |
| `execution_profile_invalid` | Profile fields or deadline relationships are invalid. |
| `execution_profile_drift` | Locked, observed, and recomputed execution-profile hashes differ. |
| `worker_input_capacity_exceeded` | Dataset source/meta bytes exceed the locked Worker input limit. |
| `worker_source_capacity_exceeded` | The largest source exceeds the locked Worker source limit. |
| `candidate_database_capacity_exceeded` | The database estimate exceeds the locked candidate limit. |
| `memory_headroom_insufficient` | Memory requirement, arithmetic, or current availability fails. |
| `disk_headroom_insufficient` | Disk requirement, arithmetic, or current availability fails. |
| `rollback_baseline_invalid` | Protected input, rollback, Editor, Service, query, or generation state is unsafe. |
| `outstanding_resources_detected` | A prior Worker, Parser, handle, or staging owner remains. |
| `stage_4_authorization_missing` | Authorization is absent, pending, revoked, incomplete, or for another stage. |
| `stage_4_authorization_expired` | The approved authorization is not current. |

The report retains all independently detected reasons in the stable check
order. It never changes limits, removes a bucket, edits the evidence, retries a
capture, activates a profile, or falls back to an older route.

## 10. Harness ownership and exit codes

The Project Service POC exposes:

```text
representative-preflight
  --project-root <Unity project root>
  --evidence <entry JSON below the owned report root>
  --report <result JSON below the owned report root>
```

Both files must resolve below
`Library/ResDB/reports/representative-project-entry-v1/`, remain inside the
selected checkout, and cross no reparse point. Evidence and result paths must
differ. Result replacement is same-directory and atomic.

Exit code `0` means `ready_for_stage_4_canary`; exit code `2` means a valid
blocked result was written; exit code `1` means the harness could not establish
or write a trustworthy result. No exit code starts Stage 4.

## 11. Required validation and next boundary

Contract tests must cover a complete ready record, duplicate/unknown JSON,
identity drift, aggregate tampering, a 33-lane estimate, Worker total-input
pressure, source/database pressure, memory/disk insufficiency, stale evidence,
missing authorization, output sanitization, and project-local containment.

Passing those tests permits only preparation of a real sanitized entry record.
Before a representative project is inspected or a large source is opened, the
operator must provide advance notice and obtain the explicit authorization
required above. Fixture or generated results cannot be copied into a
representative entry and cannot be reported as Acceptance B PASS.

The accepted offline preparation path is
[Representative Project Entry Composition v1](representative-project-entry-composition-v1.md).
It verifies the locked dataset and current production settings, derives only
the bounded routing/lock/resource/freshness fields, and preserves all explicit
identity, safety, execution-profile, resource-observation, and authorization
inputs. Composition success does not replace this preflight decision.

## 12. Current implementation status

The Project Service POC implements the strict evidence codec, duplicate and
unknown-property rejection, canonical dataset and execution-profile hashes,
all cross-field gates, project-local/reparse-safe report ownership, atomic
result replacement, stable decisions, and CLI exit codes.

The focused entry closure passes 11/11 fixtures. Dataset preparation passes 8/8
fixtures, and entry composition passes 5/5 fixtures including strict request
and dataset rejection, production-settings drift retention, exact 4- and
33-lane projections, locked-versus-observed production Worker limits,
input/resource pressure, source non-access, atomic nonreplacement, and CLI
dispatch. The complete Project Service suite passes
102/102, and the production-embedding Sidecar suite passes 44/44 offline with
zero compiler warnings or errors. The preflight CLI distribution path also
produced a bounded blocked report with the expected exit code for intentionally
stale synthetic evidence and did not expose its project path.

All validation inputs were generated below the repository fixture's ignored
`Library/ResDB`. A separately authorized private dataset capture remains local
and was not consumed by the composition fixtures. No representative entry has
been composed, no Unity operation or full build has started, and no Stage 4
authorization has been granted or consumed by this implementation slice.
