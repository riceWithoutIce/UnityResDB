# Rebuild Projection Gate v1 Contract

## Purpose

The Rebuild Projection Gate estimates a bounded full-index duration from
source-free Dataset aggregates and generated calibration evidence. A projection
disposition is evidence for a later user decision; it never starts or
authorizes a rebuild by itself.

## Full Rebuild v1 advisory boundary

`resdb-representative-v1-rebuild-advisory-v1` is a parallel, advisory-only
consumer for `full_rebuild_coverage_v1`. It does not replace or reinterpret the
strict projection input, route-evidence, calibration, or report artifacts
defined below. Historical consumers keep their existing v4 admission meaning.

The v1 advisory validates an already published immutable Dataset through the
same capture receipt, canonical Manifest, records digest, record ordering,
coverage, Provider aggregate, and source-free JSONL checks. It never resolves
or opens a project source or `.meta` file. Its route projection follows the
enabled v1 Worker policy:

- opaque and code records are `identity_only`;
- ordinary Unity YAML is `ordinary_yaml`;
- Unity Scene or Prefab YAML at or above the effective activation threshold is
  `deferred_large_yaml`, with identity present and graph parsing explicitly
  incomplete.

The advisory does not request or infer `large_yaml_v4` prefix admission. It
binds the capture receipt, Manifest, records, scope, settings, effective
profile, tool source snapshot, calibration report, Provider mapping, and
coverage policy. Its Dataset snapshot digest is an immutable-evidence binding,
recomputed on every report read from the capture receipt, Manifest, records,
and scope digests. It is not a claim that the current project still has equal
content.

The report contains only aggregate route/size counts and bytes, aggregate
Provider and coverage totals, assumptions, uncertainty tokens, a conservative
timing lower bound, an optional upper bound, and one risk band: `low`,
`elevated`, `high`, or `unknown`. Missing calibration, unsupported route/size
distribution, or arithmetic uncertainty yields `unknown`; no timing guarantee
is fabricated. Even a numeric risk band remains `advisory_only` and never
sets the strict `eligible_for_user_authorization` decision.

Calibration may reuse a validated generated strict projection report only when
its tool source snapshot, settings and effective-profile identities, immutable
Dataset receipt/Manifest/records/scope binding, and mapped route/size/count
distribution exactly match the advisory input. A missing or incompatible
calibration produces `unknown` with no upper bound; it cannot produce a numeric
risk band. For a compatible calibration, only exact route/size cells apply.
Deferred-large-YAML may use identity work only when a matching identity size
cell exists and remains explicitly marked as a proxy. Distribution staleness
and absence of live content equality always remain disclosed. Actual Worker
admission, Source Epoch convergence, drift checks, validation, atomic
publication, query incompleteness, cancellation, and cleanup/fail-closed
behavior remain authoritative and unchanged.

The advisory report uses create-new durable publication beneath an owned
Project Service report root and deletes its output on failure. It contains no
resource path, GUID, per-record digest, raw Dataset record, machine identity,
or user identity. Existing strict projection artifacts are never replaced or
rewritten.

## Dataset input boundary

`resdb-rebuild-projection-input-v2` has two explicit source kinds:

- `sanitized_aggregate` is eligible for a real projection only after the
  strict adapter validates one immutable Representative Dataset.
- `synthetic_calibration` is diagnostic input and always produces
  `INCONCLUSIVE` for real-run eligibility.

The strict adapter reads only the capture result, Dataset Manifest, and locked
JSONL record stream. It does not reopen project sources. It verifies canonical
JSON, the capture-result-to-Manifest binding, Manifest and record byte digests,
record order and uniqueness, record states, Provider classification and
aggregates, and exact coverage before atomically publishing a new canonical
input. Production adaptation also retains the Representative Project Entry
minimum resource-count gate; only the focused generated-fixture entry point may
exercise smaller bounded datasets.

The sanitized input contains no logical or physical path, record GUID,
per-record source or meta digest, raw record, process identity, user identity,
or machine identity. It binds the capture-result, Manifest, records, and scope
digests; projection source snapshot; settings and effective-profile digests;
Provider mapping; route and size policy identities; coverage counters;
Provider aggregates; nonzero route/size buckets; and a canonical digest binding
the records, settings, effective profile, effective v4 mode, and per-indexed-
record production route/admission decisions.

Every indexed record contributes to exactly one route/size bucket. Missing
meta, orphan meta, and invalid meta records remain explicit excluded coverage
and never enter a production route.

## Dataset-snapshot and prefix-bound evidence preparation

New integrated Dataset captures produce settings and route artifacts during the
same stable source/meta capture pass. The capture pins automatic settings before
reading records, retains the complete source/meta locks and terminal identity
checks, then checks effective settings again before publication. The supported
`representative-prepare-manifest` entry remains the sole integrated capture
producer. Existing published Datasets are not changed; the separately bounded
materializer remains available for those Datasets under its own authorization.

The route evidence uses `resdb-rebuild-projection-route-evidence-v1` in canonical
Dataset order. Identity-only records and
YAML records whose production route is deterministic from Provider capability
and the effective activation threshold emit their canonical route binding from
the accepted Dataset snapshot without resolving or opening a physical source or
meta file. That binding does not claim that the live project still has equal
content; current-project freshness remains a separate admission concern.

Only provider-capable YAML records at or above the effective threshold are
prefix-dependent. For each such record, integrated capture retains at most the
existing 4096-byte prefix during the complete stable source hash pass, verifies
the meta GUID from that same stable meta read, delegates admission to the
production document-range/v4 owner, and performs terminal identity and settings
checks. Prefix
bytes are part of the complete source stream and are not added again to the
logical read budget. Raw prefixes, paths, GUIDs, digests, and file identities
are not persisted in telemetry or planning output.

An integrated capture publishes `integrated-route-binding.json` last. Its
`resdb-integrated-dataset-route-binding-v1` document binds the terminal capture
receipt, Dataset ID, Manifest and records digests, settings and route artifact
digests, the pair commit digest, effective configuration/profile digests and
mode. Consumers must validate the canonical marker, all members and exact
record coverage together. A missing, partial, stale or conflicting marker is
not an integrated Dataset/evidence pair. The final marker uses a flushed
create-new temporary file and atomic rename. The capture never replaces an
older Dataset or evidence member.

Publication is a create-new three-file protocol. The canonical settings and
route artifacts are written first from a unique owned staging directory, and
`projection-evidence.commit.json` is atomically renamed into place last, after
the temporary marker is durable and staging cleanup succeeds. The commit marker
binds both artifact byte lengths and SHA-256 digests plus the Dataset records,
settings, profile, and effective-mode bindings. Consumers accept the pair only
when the marker and both artifacts validate together. Missing or partial files,
digest drift, ownership conflicts, cancellation, source/settings drift, and
cleanup fail closed; unrelated evidence is never adopted or replaced.

The internal `projection-route-evidence-materialize` command performs only this
preparation step and requires every argument exactly once:

```text
--project-root <Unity project root>
--dataset <published dataset directory>
--expected-manifest-sha256 <locked manifest digest>
```

It does not run projection, an external index, or Full Rebuild. A successful
pair remains input to a separately authorized projection admission.

The internal `projection-route-evidence-plan` command accepts the same three
arguments and performs only source-free preparation planning. It validates the
accepted Manifest, capture receipt, canonical JSONL stream, pinned settings,
record ordering, coverage, and terminal settings binding without resolving a
physical resource path or publishing route evidence. Its sanitized JSON output
contains indexed and deterministic-route counts, the exact prefix-dependent
count and locked source/meta bytes, JSONL bytes, the prefix-probe bytes already
included in the source stream, and conservative duration inputs only.

The conservative estimate uses the larger of byte scaling and record scaling
against the frozen TASK-020 baseline (`77,477,311,846` read bytes, `135,588`
records, and `3,295,327` milliseconds), then applies a `5/4` contingency. Byte
scaling includes the one JSONL pass plus candidate source and meta bytes; it
does not double-count prefix bytes. The reported comparison to the existing
`600,000` millisecond materialization bound is planning evidence, not execution
authorization.

## Route and size policy

Route ownership uses `production-route-admission-v2`. The adapter never derives
v4 ownership from extension, Provider, and length alone. Each indexed record
must have sanitized route evidence in the same canonical order as the locked
records. Identity and deterministic ordinary-YAML decisions bind the immutable
Dataset record plus pinned production capability and threshold inputs; they are
not live content-equality claims. Every `large_yaml_v4` decision additionally
requires complete live candidate source/meta binding, effective `automatic`
mode, and admitted same-session YAML-prefix evidence. Missing, stale,
inconsistent, `off`, `manual_only`, or non-admitted evidence fails closed and
cannot publish an eligible input.

With that strict evidence:

- opaque and code records use `identity_only`;
- supported YAML below the effective v4 activation threshold and YAML without
  v4 admission capability use `ordinary_yaml`;
- supported YAML at or above the effective v4 activation threshold uses
  `large_yaml_v4` only when its source-bound prefix admission was successful.

`source-bytes-64mib-256mib-v1` classifies the locked source byte length:

- `small`: less than 64 MiB;
- `medium`: at least 64 MiB and less than 256 MiB;
- `large`: at least 256 MiB.

The input records the effective activation threshold independently of the size
policy. A settings change can therefore move a record between ordinary and v4
route ownership without changing its size bucket.

## Projection and fail-closed rules

Calibration cells bind their production route, size bucket, record count,
total and largest generated source bytes, configuration digest, timing,
capacity, publication, and cleanup evidence. Projection uses a conservative
per-record cost only for an exact route/size match. If any input bucket lacks
applicable calibration, the disposition is `INCONCLUSIVE`.

The report embeds the validated input and its canonical digest, the projection
source snapshot, required assumptions, all calibration cells, configuration
digest, formula outputs, uncertainty, publication observation, and cleanup
outcome. A sanitized input bound to another source snapshot is rejected before
any calibration cell executes. Cancellation is observed after the final mixed
cell returns and before projection calculation, report creation, or persistence;
terminal cancellation publishes no report.

Missing, malformed, noncanonical, stale, mismatched, incomplete, cancelled, or
unowned evidence fails closed and cannot publish a qualifying input or eligible
projection. The existing 600-second and 750-second decision bands remain
unchanged.

## Internal execution entry

The internal `rebuild-projection-execute` command closes the production-shaped
execution seam without opening project resources. It requires every argument
exactly once:

```text
--project-root <Unity project root>
--run-id <bounded execution identity>
--dataset <published dataset directory>
--expected-manifest-sha256 <locked manifest digest>
--route-evidence <capture/projection-route-evidence.json>
--settings <capture/projection-settings.json>
--source-snapshot-sha256 <code and configuration digest>
--output-root <the run's owned Project Service report root>
```

The settings artifact is the canonical effective
`IndexWorkerAttemptSettingsHandoff`. The route artifact is canonical
`resdb-rebuild-projection-route-evidence-v1`; both are direct children of the
published Dataset capture and use their fixed names. A canonical
`projection-evidence.commit.json` marker must bind the complete pair before the
execution coordinator will read either artifact. The output root must equal
the report root derived from `project-root` plus `run-id`. Missing, duplicate,
unknown, ambiguously owned, or pre-existing output inputs are rejected.

The coordinator reads the strict artifacts, runs the existing Dataset adapter,
removes and verifies removal of its transient `projection-input.json`, then
invokes the existing projection runner with the same production calibration
executor used by the focused gate tests. The executor uses the production
Manifest scanner, readers, route owners, Governor, aggregator, and v4 executor;
it does not synthesize route or timing results.

Exactly one `rebuild-projection-execution.json` disposition is created for an
admitted output path. A completed disposition embeds the existing projection
report, including Dataset/input/route/settings/profile digests, coverage,
route-size buckets, calibration cells, inclusive and exclusive timing,
projection band, reason, publication and cleanup evidence. Preflight evidence,
terminal cancellation, or cleanup failure produces a source-free `BLOCKED`
disposition with no embedded projection report and cannot be eligible. An exact
route-size calibration gap embeds the completed report but remains
`INCONCLUSIVE`. Output ownership is recorded as `project_service_report_root`;
no physical or logical resource path is persisted.
