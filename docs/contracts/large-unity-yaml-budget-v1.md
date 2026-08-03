# Large Unity YAML Budget v1 Contract

Status: accepted semantic baseline. Numeric thresholds and runtime activation
remain evidence-gated. This contract does not claim that the production Worker
already implements size-aware budgets.

Contract identity:

```text
large-unity-yaml-budget/v1
```

This contract defines deterministic, bounded per-file time-budget selection for
large Unity YAML inputs. It preserves mandatory coverage, one selected managed
Parser engine, provisional Fact handling, hard resource limits, and fail-closed
publication.

## 1. Decision

- Budget selection is a generic table keyed by Provider kind.
- The first evidence-gated profile is `unity_yaml_scene`.
- `unity_yaml_prefab` is reserved by the generic mechanism but remains disabled
  until a separate calibration and policy decision approve it.
- Other Unity YAML kinds continue to use the standard file budget unless a
  later versioned decision enables their own profile.
- A larger time budget and permission to publish a degraded generation are
  independent policies.

The objective is to give unavoidable large-input work a predictable opportunity
to finish. It is not an exemption from coverage, correctness, memory, disk,
CPU, cancellation, liveness, or publication requirements.

## 2. Controlling contracts

This contract refines, but does not widen, the following contracts:

- `external-source-parser-v1.md` controls syntax, Provider semantics, stable
  source/meta capture, Facts, Evidence, and file outcomes.
- `index-worker-control-v1.md` controls one bounded Worker, request identity,
  hard limits, cancellation, staging, and publication.
- `external-source-reference-index-v1.md` controls mandatory source coverage
  and graph semantics.
- `unity-yaml-document-range-parallelism-v1.md` records the rejected historical
  full-index POC.
- `unity-yaml-document-range-parallelism-v2.md` controls the separate,
  disabled-by-default size-targeted virtual document-range POC.
- `manual-large-scene-v1.md` controls the conditional manual fallback and its
  distinct `manual_required` outcome.

When this contract is inactive, every Unity YAML input retains the standard
30-second per-file budget. Activating it requires locked numeric values, a
versioned configuration identity, implementation acceptance, and a compatible
Worker protocol. Missing or invalid policy data never enables a larger budget.

## 3. Policy model

An activated policy binds these values:

```text
policy_id
policy_version
standard_timeout_seconds
finalize_reserve_seconds
profiles[]
  provider_kind
  enabled
  threshold_bytes
  timeout_seconds
```

The canonical v1 standard budget is:

```text
standard_timeout_seconds = 30
```

Each enabled profile must have one positive byte threshold and one finite
timeout greater than the standard timeout. Duplicate Provider kinds, unknown
members, unknown Provider kinds, non-integral values, missing values, or values
outside reviewed hard bounds invalidate the policy before a Worker starts.

The policy identity and canonical configuration hash must be bound into the
Worker request, status, generated report, and publication receipt. Adding those
bindings to an existing protocol requires its normal versioning and compatibility
review; this document alone does not mutate an existing request schema.

### 3.1 v1 authorization table

| Provider kind | Extended budget | Timeout degradation |
| --- | --- | --- |
| `unity_yaml_scene` | Evidence-gated enablement | Governed by a separate explicit publication policy |
| `unity_yaml_prefab` | Reserved and disabled | Not allowed |
| Every other kind | Disabled | Not allowed by this contract |

Enabling a previously disabled Provider kind changes the policy version and
requires its own locked calibration and acceptance. It does not require a new
scheduling architecture when the generic profile protocol remains compatible.

## 4. Classification

Classification uses only data already bound to the stable source attempt:

- the reviewed `provider_kind`; and
- the exact `source_length_bytes` recorded by the authoritative Manifest or
  stable source receipt.

The Worker does not open or partially parse YAML to estimate complexity.
Classification is inclusive at the boundary:

```text
large = profile.enabled && source_length_bytes >= profile.threshold_bytes
```

A `.unity` source classified by the Unity YAML Provider as
`unity_yaml_scene` may use the enabled scene profile. Filename text or extension
alone cannot convert another Provider kind into an eligible input.

The classification result, source length, effective timeout, policy identity,
and policy hash are immutable for the attempt. A later length, hash,
source-handle, path-identity, or `.meta` mismatch is `source_changed`; it does
not cause silent reclassification or an in-place retry.

The existing large-source threshold that chooses the stable read or text-supply
path remains separate. Changing that implementation threshold cannot implicitly
change a time budget.

## 5. Scheduling

Within one candidate generation, the Worker schedules:

1. standard-budget source attempts in canonical Manifest order; then
2. large-budget source attempts in canonical Manifest order.

This prevents one expected long Scene attempt from delaying provisional work
for ordinary inputs. It does not permit a second Worker, an unbounded queue, or
publication before the complete candidate has a terminal result.

Parser concurrency remains the one bounded pool owned by the Index Worker.
Scheduling class cannot change semantic output, Fact order normalization,
generation identity, or deterministic SQLite content.

## 6. Effective file deadline

The selected file deadline covers the complete source attempt from acquiring
the stable source handle through:

- byte accounting and streaming SHA-256;
- decoding and Parser events;
- Provider work and provisional FactBatch transport;
- source/meta stability revalidation; and
- the attempt terminal accepted by the Aggregator.

Manifest construction and classification remain independently bounded. No
unmetered read, hash, Parser, Provider, drain, or finalization phase may be used
to move large-input work outside the effective file deadline.

The same strong-identity source handle supplies bytes to hashing and Parser
consumption. The larger deadline does not permit physical copying or splitting,
reserializing, importing, or modifying the source asset.

This budget contract does not activate in-file parallelism. The rejected
`unity-yaml-document-range-parallelism/v1` contract remains historical. Only
the limited `unity-yaml-document-range-parallelism/v2` POC may now form logical
ranges at validated, complete YAML document boundaries. Those ranges remain
views over one immutable source handle, share this contract's complete-file
deadline and resource envelope, and cannot publish partial-file results.
Production use after a POC pass requires a separate integration decision.

The Worker job elapsed limit must be at least the largest enabled file timeout
plus the locked finalization reserve and all required bounded overhead. An
inconsistent request fails validation before parsing; it does not silently
raise the job limit.

## 7. Independent hard limits

Only the eligible file's time budget changes. These limits remain independent:

- input bytes and decoded/materialized Scalar bounds;
- Parser depth, document, event, and reference bounds;
- FactBatch, queue, and provisional staging bounds;
- Working Set, Private Bytes, managed heap, and protected memory reserve;
- CPU-pressure and Editor-coexistence bounds;
- disk, temporary-space, SQLite, and write-amplification bounds;
- cancellation latency, heartbeat, Worker liveness, and total job elapsed
  bounds; and
- source identity, correctness, rollback, integrity, and publication guards.

Reaching a memory, disk, syntax, semantic, identity, stage, job, or liveness
limit is not converted into `file_timeout` and is not eligible for Scene timeout
degradation.

After a file deadline, Parser and Provider work must stop within the locked
cancellation bound. Failure to stop escalates to a Worker liveness failure; no
background attempt may continue producing or retaining provisional Facts.

## 8. File and generation outcomes

An eligible large Scene that completes within its selected deadline follows the
ordinary success path. Its Facts and Evidence must be exactly equivalent to the
same Parser and Provider operating under any larger diagnostic deadline.

An eligible large Scene that reaches its selected deadline records:

```text
provider_kind = unity_yaml_scene
outcome = failed
failure_code = file_timeout
committed_fact_count = 0
```

- An existing identity retains exactly its last-known-good Facts, marked stale
  with the current failure evidence.
- A new identity retains identity-only coverage with unknown outgoing Facts.
- No Parser event or partial Fact from the failed attempt becomes visible.
- Unrelated stable attempts may finish the candidate.
- The candidate is `valid_degraded`, never `valid_complete`.

A Prefab or other Provider kind that reaches its deadline is not admitted by
the Scene degradation rule. It follows the existing fail-closed Worker and
publication behavior.

An explicitly activated `manual-large-scene/v1` policy may instead classify a
locked-threshold Scene as `manual_required` before Parser admission. That state
is not `file_timeout`, because no attempt or deadline elapsed. It is not enabled
by this budget contract or by an observed timeout.

## 9. Publication independence

Size-aware budgeting may become the default parsing policy after its numeric
values and implementation pass acceptance. Production publication still
requires `valid_complete` by default.

- A completed large Scene contributes to a normal `valid_complete` candidate.
- A final Scene `file_timeout` produces a `valid_degraded` candidate.
- With `require_complete` active, that candidate cannot replace the active
  generation; the prior active generation remains readable.
- Publishing the degraded candidate requires a separate, explicit, generic,
  versioned policy equivalent to `allow_scene_timeout_degraded`.
- The degraded publication policy is disabled by default and cannot be enabled
  by file size, timeout, a local limits profile, or one observed project.

Enabling a larger budget never implies enabling degraded publication. Enabling
a new budget profile never adds that Provider kind to a degradation allowlist.
The manual-required-only degraded policy defined by `manual-large-scene/v1` is
also independent and must be activated atomically with that explicit mode.

## 10. Status and query visibility

An implementation must expose enough data to distinguish standard work,
large-budget work, timeout degradation, and a stale active generation. Status
and attempt evidence include at least:

- budget policy identity, version, and configuration hash;
- source length and Provider kind;
- budget class and effective timeout;
- elapsed time and terminal outcome;
- counts of timed-out, stale, and unknown-coverage sources; and
- active generation validity, completeness, and freshness.

No status or query may report a timed-out source as freshly covered. Queries
return last-known-good stale Facts with explicit markers when that generation
is selected. `require_fresh` fails quickly for stale or unknown coverage and
does not wait for another parse attempt.

Status/schema additions must follow the owning protocol's versioning rules.
Reports may contain generic policy values, aggregate metrics, and opaque sample
identities, but tracked artifacts must not contain a consumer identity, source
path, or source content.

## 11. Calibration and acceptance

Numeric selection begins with a discovery run and ends with a separately locked
acceptance run. The locked dataset records source type and size distribution and
contains representative inputs on both sides of the proposed threshold.

Cold and warm results remain separate. The locked configuration runs at least
three times and records:

- per-file elapsed p50, p95, p99, maximum, and completion rate;
- input MiB/s, Parser events/s, and Facts/s;
- Working Set, Private Bytes, managed allocation, LOH, and GC observations;
- disk and temporary-space observations;
- cancellation and post-timeout drain latency;
- source/meta stability and semantic equality; and
- ordinary-input progress before large Scene scheduling.

The threshold must leave reviewed cold-tail headroom below the standard
30-second budget. The large Scene timeout must be a fixed finite value derived
from the locked cold tail plus reviewed headroom, subject to the independent
job and resource limits.

Activation requires all of the following:

- the locked timeout-driving Scene cohort completes within the proposed large
  deadline in every required acceptance run;
- exact Parser/Provider output matches the established semantic baseline;
- no memory, disk, cancellation, liveness, identity, or integrity guard fails;
- standard inputs do not regress beyond their locked bounds; and
- status and receipts report the selected policy and effective budget exactly.

If the representative large Scene cannot complete within the maximum acceptable
bounded wait, the result remains an explicit coverage boundary. The deadline is
not raised repeatedly until the sample passes. A separately approved
document-range POC may evaluate the same selected Parser engine under its own
fixed acceptance boundary; the budget profile alone cannot enable that route.

Thresholds cannot be changed after acceptance results are observed. A new value
requires a new policy version and another locked acceptance run. Values are
generic library policy, not consumer-specific overrides.

## 12. Prefab and future profiles

The generic profile shape intentionally avoids a Scene-only Worker protocol,
but v1 evidence authorizes only the Scene profile. Enabling
`unity_yaml_prefab` requires a separate read-only calibration covering Prefab
size distribution, cold/warm tail, completion, memory, cancellation, and exact
Facts.

Prefab budget enablement does not authorize Prefab timeout degradation. That
would require an independent publication-policy decision with its own coverage
and query analysis.

Animation, material, controller, and other Unity YAML profiles follow the same
rule: reserved implementation shape is not approval to enable them.

## 13. Compatibility and supersession

This contract supersedes only the earlier statement that every large Unity
Scene must use one unchanged per-file timeout. After activation:

- standard inputs retain the 30-second budget;
- an eligible Scene receives the exact budget selected by the locked profile;
  and
- all prior correctness, identity, resource, cancellation, atomicity,
  completeness, and publication rules remain in force.

An implementation that changes Worker request, status, receipt, settings, or
coverage identities must version those protocols and perform the required full
rebuild or compatibility transition. Existing generations remain immutable.

## 14. Non-goals

This contract does not approve:

- excluding or silently skipping Scene, Prefab, or other mandatory inputs;
  explicit `manual_required` deferral is governed only by its separate
  versioned contract and remains visible as incomplete coverage;
- changing source assets to satisfy an acceptance boundary;
- a size-proportional or unbounded timeout formula;
- automatic machine-specific tuning;
- a second Parser engine, Parser-engine fallback, or asset-type-specific Parser
  engine;
- production document-range parallelism without its own integration decision;
- relaxed memory, disk, CPU, cancellation, identity, or correctness limits;
- degraded publication by default; or
- any project-scale acceptance execution without separate authorization.

## 15. Pending numeric lock

The following values remain unset until calibration:

| Value | Current state |
| --- | --- |
| Scene `threshold_bytes` | Pending locked evidence |
| Scene `timeout_seconds` | Pending locked evidence |
| `finalize_reserve_seconds` | Pending locked evidence |

Until all three values, their hard validation ranges, and their policy hash are
reviewed and locked, `large-unity-yaml-budget/v1` remains inactive and the
standard 30-second per-file budget controls production behavior.
