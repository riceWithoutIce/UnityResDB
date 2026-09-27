# Representative Dataset Manifest v1 Contract

Status: accepted Acceptance B Stage 4A evidence-preparation contract. This
contract freezes a private, project-local dataset snapshot for the separately
reviewed representative entry preflight. It does not start Unity, a Project
Service, an Index Worker, or a Parser, and it grants no canary authority.

Contract identity:

```text
resdb-representative-dataset-manifest/v1
```

The descriptor and JSONL record shapes are defined by
[representative-dataset-manifest-v1.schema.json](representative-dataset-manifest-v1.schema.json).

## 1. Ownership and privacy

One capture publishes its Dataset only below:

```text
Library/ResDB/reports/representative-project-entry-v1/<capture>/dataset/
```

The final directory contains exactly:

```text
manifest.json
records-by-path.jsonl
```

The direct capture parent also owns `capture-status.json` and one immutable
`capture-result.json` under the
[Representative Capture Observability v1 contract](representative-capture-observability-v1.md).
Those control documents remain outside `dataset/` and do not change its exact
two-file atomic publication shape.

The detailed records contain project-relative logical paths and source/meta
SHA-256 values. They are private local evidence: they must not be committed,
attached to an issue, copied into tracked documentation, or emitted on the
console. The descriptor contains only bounded aggregate and integrity data,
but its dataset identity and hashes remain local as well.

Preparation uses a sibling staging directory on the same volume. The final
directory must not already exist. Publication is one same-volume directory
rename after every check passes. Cancellation or failure removes owned staging
and never replaces or partially populates a final capture.

Every output and staging segment must remain below the selected checkout and
must cross no reparse point. Source enumeration also fails closed on any
reparse point instead of following it.

## 2. Explicit source scope

The caller supplies one or more non-overlapping Unity logical roots plus zero
or more production exclude expressions. Roots are canonical `Assets` or
`Packages/<package>` paths. They are resolved with the same production root and
exclude rules used by the external Worker route.

The preparer never discovers another checkout, broadens a root, removes an
exclude, or substitutes a missing Package. Directory `.meta` files are not
resource records. Every other source or orphan `.meta` within scope is retained
in the private inventory. Deterministic `.meta` content failures are retained
as `invalid_meta`; they do not stop enumeration. Reparse points, I/O failures,
source drift, cancellation, and containment failures still fail the capture.

`scope_sha256` locks a compact UTF-8 JSON projection containing the sorted
logical roots, sorted excludes, production resource-class policy identity, and
Provider mapping identity. It contains no physical path.

## 3. Record states and canonical order

`records-by-path.jsonl` contains one compact JSON object plus LF per record and
is sorted by normalized logical path using the Manifest Reconcile ordinal
ordering. Duplicate logical paths fail the capture.

States remain distinct:

- `indexed`: source and `.meta` both exist; GUID and both content locks are
  required;
- `missing_meta`: only the source exists; the source content lock is required;
- `orphan_meta`: only the `.meta` exists; its content lock is required and a
  parsed GUID is retained when present; and
- `invalid_meta`: `.meta` exists but structured parsing failed; available
  source/meta content locks, a null GUID, and a stable failure code are
  required.

Each content lock contains exact byte length and lowercase SHA-256. Indexed
records use the production `resource_class` and the Provider bucket mapping
`unity_yaml_v1` for `yaml_candidate`, otherwise `opaque_identity_v1`.

Only `indexed` records contribute to the Stage 4 dataset resource count,
source/meta byte totals, largest-source value, and Provider buckets.
`missing_meta`, `orphan_meta`, and `invalid_meta` remain visible in descriptor
counts and the private JSONL but do not masquerade as Worker inputs. A capture
with `invalid_meta_count > 0` is a stable dataset with explicitly incomplete
indexable coverage; it is not evidence that every scoped resource is valid.
For compatibility with previously captured v1 datasets, readers treat an
absent `invalid_meta_count` as zero and an absent failure code as null. New
writers emit a nonzero count, and every `invalid_meta` record must emit its
code.

## 4. Stable streaming capture

Preparation is sequential and content is never buffered as a whole:

1. enumerate and canonically sort a pre-capture inventory;
2. for each record, stream-hash `.meta` before source when both exist;
3. require a strong Windows volume/file identity for every opened file;
4. verify the opened handle and current path before and after each complete
   hash pass;
5. revalidate the `.meta` seal after an indexed source completes;
6. enumerate and sort a post-capture inventory and require it to match the
   pre-capture inventory byte-for-byte; and
7. re-open every captured path and require its final strong identity to match
   the identity sealed by its hash pass.

The preparer uses one active content stream at a time, a pooled fixed-size
buffer, `FileAccess.Read`, and no content capture. All streams, enumerators,
hash objects, pooled buffers, and temporary writers are released on success,
failure, and cancellation. A weak-identity fallback is not accepted for this
representative evidence.

Source and `.meta` bytes are never rewritten, split, copied into the report, or
opened through Unity APIs. Preparation does not parse Scene or Prefab YAML.

## 5. Descriptor integrity and aggregate

`manifest.json` is UTF-8 without BOM and ends in one LF. It records:

- dataset and capture identities;
- the scope lock and policy identities;
- JSONL byte length and SHA-256;
- equal pre/post inventory SHA-256 values;
- record-state counts, including `invalid_meta_count`;
- indexed source/meta totals and largest source;
- sorted Provider/resource-class buckets; and
- bounded capture telemetry.

Provider buckets must exactly sum to `resource_count`, `source_bytes`, and
`meta_bytes`; their maximum source must equal `largest_source_bytes` when the
dataset is nonempty. The descriptor records actual bytes read, complete hash
passes, final identity checks, elapsed time, and an immutable
`maximum_open_streams = 1`.

Manifest telemetry preserves the legacy accounting boundary: source content
bytes count stable capture reads, while meta content bytes include inventory
fingerprint lengths, stable capture, and pair revalidation reads. The separate
terminal capture receipt counts both source and meta inventory stream bytes as
well as stable capture/revalidation bytes. Its inventory counters are measured
at the stream boundary, so an opaque structured-extension prefix remains
counted and an oversized `.meta` rejected before opening remains zero. This
receipt accounting does not alter the legacy Dataset descriptor or digest.

The `manifest_sha256` consumed by the representative entry evidence is the
lowercase SHA-256 of the complete `manifest.json` bytes, including its final
LF. The entry's sanitized projection and aggregate lock are computed later;
this preparer does not create or repair them.

## 6. Authority boundary

A successful capture proves only that one private dataset snapshot was stable
during preparation. It does not establish:

- project, checkout, product, runtime, or settings identity;
- automatic routing or final document ranges;
- an estimated candidate database size or an execution profile;
- memory, disk, Editor, Service, rollback, or resource-owner safety;
- Stage 4 authorization; or
- representative build or query acceptance.

Those values remain independent inputs to
[Representative Project Entry Composition v1](representative-project-entry-composition-v1.md),
which produces evidence governed by
[Representative Project Entry v1](representative-project-entry-v1.md). Missing
inputs must block composition rather than receive guessed defaults. Composition
also requires a strict successful terminal capture result whose scope, Dataset
identity, schema, and Manifest digest exactly bind this Dataset.

## 7. CLI and validation

The Project Service POC exposes:

```text
representative-prepare-manifest
  --project-root <Unity project root>
  --output <new dataset directory below the owned entry report root>
  --root <logical Unity root> [--root ...]
  [--exclude <production exclude expression> ...]
```

Exit `0` means the final two-file capture, its bound immutable successful
receipt, and the integrated sanitized route-evidence binding were published,
including any deterministic per-file `invalid_meta` records. The integrated
binding uses pinned effective automatic settings and production v4 prefix
admission during the same stable source/meta pass that creates content locks.
Only prefix-dependent records retain a bounded prefix in memory; that prefix is
never written to the Dataset or route artifact. Exit `1` means a structural,
stability, route, evidence, safety, or
cancellation failure prevented a trustworthy final capture. A receipt-write
failure after Dataset publication preserves that Dataset but still fails
closed. The command never starts the canary.

Contract tests must cover deterministic records, aggregate arithmetic,
missing/orphan/invalid states, invalid-meta continuation and listing, source
immutability, strong-identity drift, cancellation cleanup, output
containment/nonreplacement, and reparse rejection. Tests use only generated
project-local fixtures; they do not read a representative project.
