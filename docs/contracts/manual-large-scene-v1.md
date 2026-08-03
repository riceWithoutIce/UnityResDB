# Manual Large Scene v1 Contract

Status: accepted as an eligible conditional fallback and still inactive. The
locked `unity-yaml-document-range-parallelism/v1` POC has been rejected, but
eligibility does not enable this policy. Explicit versioned activation remains
required. This contract does not claim runtime implementation.

Contract identity:

```text
manual-large-scene/v1
```

## 1. Decision

The fallback introduces one versioned operating mode:

```text
large_scene_mode = automatic | manual
```

- `automatic` is the default and preserves the ordinary mandatory Scene parse
  path, including the effective finite file budget.
- `manual` defers only locked-threshold `unity_yaml_scene` inputs before Parser
  admission. Ordinary assets and nonqualifying Scenes continue automatic
  maintenance.
- Version 1 does not defer Prefabs or any other Provider kind.
- The mode cannot change because one Scene timed out, one build failed, or a
  resource limit was reached.
- Enabling, disabling, or changing the policy is an explicit project control
  action bound to a versioned policy identity and canonical hash.

The objective is to keep ordinary index maintenance useful when an accepted
large Scene cannot be processed inside the automatic route's hard boundary.
It does not claim complete Scene coverage while work is deferred.

## 2. Eligibility and activation

Manual mode became eligible when the locked v1 document-range parallelism POC
recorded its rejection. Eligibility does not activate it. Evaluation or outcome
of any later document-range POC does not automatically enable, disable, or
reconfigure manual mode.

An activated policy binds at least:

```text
policy_id = manual-large-scene/v1
policy_version
large_scene_mode
provider_kind = unity_yaml_scene
threshold_bytes
manual_timeout_seconds
allow_manual_required_degraded
configuration_hash
```

The threshold and timeout are fixed, finite, generic values locked before
acceptance. They cannot be tuned per consumer, machine, path, or observed
failure. An absent policy leaves the default `automatic` mode unchanged. A
malformed, incompatible, or out-of-range replacement cannot create a new policy
epoch or start a build; the last validated policy remains authoritative. It
never silently enables deferral, automatic parsing, or a longer wait.

Changing mode or policy identity starts a new policy epoch. Existing
generations remain immutable and are not relabeled retroactively.

## 3. Classification and deferred outcome

Classification uses the stable source attempt's reviewed Provider kind and
authoritative source length:

```text
manual_required =
  large_scene_mode == manual
  && provider_kind == unity_yaml_scene
  && source_length_bytes >= threshold_bytes
```

The decision is made before Parser admission and remains immutable for that
candidate. Filename text or extension alone cannot enable it.

A deferred source records:

```text
coverage_state = manual_required
attempted = false
committed_fact_count = 0
```

`manual_required` is not `file_timeout`: no Parser attempt started and no file
deadline elapsed. It is also not a syntax, semantic, identity, memory, or
resource failure. Status, receipts, reports, and queries must preserve that
distinction.

Deferred sources are not automatically retried on idle, watcher activity,
reconcile, Editor restart, Service restart, or a later automatic build. They
remain deferred until an authorized manual request succeeds or the policy
returns to `automatic` and an ordinary attempt succeeds.

## 4. Facts, completeness, and publication

Deferral preserves the ordinary no-partial-facts boundary:

- An existing Scene identity retains exactly its last-known-good Facts, marked
  stale with `coverage_state = manual_required` for the current source epoch.
- A new Scene with a valid identity retains identity-only coverage with unknown
  outgoing Facts.
- Confirmed deletion, GUID replacement, or removal from accepted scope follows
  the normal identity contract and cannot be hidden by manual mode.
- Unrelated stable assets continue through Parser, Aggregator, and candidate
  construction.
- A candidate containing any `manual_required` source is `valid_degraded`,
  never `valid_complete`.

Manual mode is useful only if ordinary changes can still publish. Activation
therefore atomically binds an explicit, narrow degraded-publication rule:

```text
allow_manual_required_degraded = true
```

The mode and this rule share one policy version and configuration hash; neither
may become active alone. The rule permits publication only when degradation is
caused by correctly classified `manual_required` Scenes and every other
identity, correctness, resource, staging, integrity, and publication invariant
passes.

It does not permit degraded publication for `file_timeout`, syntax or semantic
failure, source change, memory or disk pressure, Parser failure, Provider
failure, corruption, or any other incomplete state. Outside an explicitly
active manual policy, `require_complete` remains the production default and a
degraded candidate cannot replace the active generation.

## 5. Manual control surface

A manual attempt is a write-capable project operation. It may be requested
only through:

- the Unity Window for the current project; or
- the authenticated project-local Project Service control surface.

The read-only MCP query and status tools cannot trigger, retry, cancel, or
approve a manual parse.

The control surface supports two bounded scopes:

```text
one deferred Scene identity
all currently deferred Scene identities
```

An `all` request snapshots the eligible identities in canonical order and uses
a bounded queue. It does not become an open-ended watcher or create one task
per Scene. At most one manually admitted large Scene is processed at a time
unless a later versioned concurrency contract explicitly changes that rule.

Every request is bound to the project instance, policy hash, base generation,
source identity set, requester operation ID, and cancellation token. Paths are
diagnostic evidence, not authorization or identity.

## 6. Manual attempt boundary

A manual request uses the same Stable Reader, selected Parser engine, Provider,
Fact/Evidence semantics, Aggregator, and atomic staging boundary as automatic
work. It is not a relaxed Parser route.

- `manual_timeout_seconds` is one fixed finite per-file deadline covering the
  complete stable read, Parser, Provider, aggregation, stability revalidation,
  and terminal drain.
- Memory, CPU, disk, queue, staging, cancellation, liveness, Editor, ordinary
  asset, and query headroom remain independent hard limits.
- Cancellation, timeout, source change, or any other failure commits zero
  Facts for that source and returns it to `manual_required` with the manual
  result recorded separately.
- A Service or Editor interruption never silently resumes a manual request.
  Recovery closes or rolls back the interrupted attempt and requires another
  explicit request.
- One failed manual attempt does not raise the timeout, widen scope, switch
  Parser engines, enable document-range parallelism, or change publication
  policy.

Generated request state, staging, reports, and cleanup evidence remain beneath
the current Unity project's `Library/ResDB` directory.

## 7. Success and later source changes

A successful manual attempt completes only after source/meta stability,
complete Facts and Evidence, complete semantic validation, Aggregator
acceptance, and atomic candidate publication rules all pass.

- Success does not mutate the currently selected generation in place.
- The Scene becomes fresh only in the next published generation containing its
  complete result.
- The generation can become `valid_complete` only when no other mandatory
  source remains deferred, stale, unknown, or failed.
- If other `manual_required` Scenes remain, a successful source may be fresh in
  a still-`valid_degraded` generation.
- Any later accepted change to that Scene creates a new source epoch and
  immediately returns it to `manual_required` while manual mode remains active.
  Old Facts become stale and cannot be reported as fresh.

Manual completion cannot permanently exempt a Scene from future source
identity and freshness checks.

## 8. Status and query visibility

Project status exposes at least:

- mode, policy identity, version, configuration hash, and locked threshold;
- deferred Scene count and the stale-versus-unknown split;
- current manual operation ID, scope, phase, elapsed time, and cancellation
  state;
- last manual result, terminal reason, policy hash, and resulting generation;
  and
- candidate and active generation validity, completeness, and freshness.

Per-source coverage distinguishes `manual_required`, `file_timeout`, failed,
stale, unknown, and fresh states. A summary cannot collapse them into one
generic skipped or failed count.

Queries may return last-known-good stale Facts with explicit manual-required
markers. A new deferred identity has no invented outgoing Facts.
`require_fresh` fails quickly when selected results include deferred, stale, or
unknown coverage; it does not wait for a manual attempt or trigger one.

## 9. Acceptance

Activation requires tests proving all of the following:

- `automatic` remains the default and is behaviorally unchanged when the
  fallback policy is absent or disabled.
- Manual classification uses only the locked Provider kind and inclusive byte
  threshold, with no Parser attempt for a deferred source.
- Ordinary assets continue building and may publish only through the atomically
  bound, manual-required-only degraded policy.
- Existing and new deferred identities expose the required stale and unknown
  coverage without partial Facts.
- Single-source and all-deferred requests are explicit, bounded, cancellable,
  project-local, and inaccessible through read-only MCP tools.
- Success becomes visible only in a later generation; a later source change
  returns the Scene to `manual_required`.
- Timeout, cancellation, source replacement, Service interruption, and every
  injected failure roll back completely and do not auto-retry.
- `require_fresh`, status, receipts, and reports distinguish deferral from an
  attempted timeout.
- Resource, cleanup, isolation, and old-generation read-continuity gates remain
  within their locked bounds.
- Tracked files contain no consumer identity, consumer path, source content,
  or run-specific evidence.

Acceptance evidence for a build that leaves any Scene deferred is reported as
`DEFERRED` for complete Scene coverage. It cannot be labeled a complete Scene
coverage pass even when all ordinary assets and query functions succeed.

## 10. Decision boundary

```text
document-range v1 POC is rejected
  -> manual-large-scene/v1 becomes eligible
  -> explicit policy enablement is still required

document-range v2 or v3 POC passes or fails
  -> manual-large-scene/v1 eligibility is unchanged
  -> policy remains inactive unless explicitly enabled
```

No timeout, process restart, failed lane, failed manual request, or observed
file size performs this transition automatically.

Any settings, control, status, receipt, coverage, query, or generation schema
change required by an implementation follows the owning protocol's normal
versioning and compatibility review. This contract does not mutate an existing
production schema or reinterpret an immutable generation.

## 11. Non-goals

This contract does not approve:

- excluding large Scenes from declared coverage or reporting them as complete;
- automatic mode switching, automatic retry, or an unbounded manual wait;
- manual deferral for Prefabs or other Provider kinds;
- physical source splitting, source modification, reimport, or temporary
  source copies;
- a second Parser engine, relaxed semantic checks, or partial Fact publication;
- degraded publication for any reason other than `manual_required` under the
  exact active policy;
- build or control actions through read-only MCP tools; or
- consumer-specific thresholds, paths, defaults, or tracked evidence.
