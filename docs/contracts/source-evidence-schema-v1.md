# Source Evidence Schema v1

## Purpose

Source Evidence records the source-integrity identity owned by each asset row.
It is a durable schema boundary for newly built generations, not a source-read,
Parser, scheduling, concurrency, or performance optimization.

The v5 SQLite application identity remains `0x52534442`. A newly built candidate
uses `PRAGMA user_version=5` and schema identity
`external-fact-staging-v5`.

## Asset fields

Every v5 `assets` row contains these required fields:

- `source_evidence_kind`: exactly `content_sha256_v1` or
  `strong_identity_v1`;
- `source_evidence_digest`: exactly 64 lowercase hexadecimal characters;
- `source_length`: the exact non-negative source length observed for the same
  stable source identity.

`content_sha256_v1` owns the complete source-content SHA-256. Its Evidence
digest must equal the row's complete `source_sha256`. Existing complete-read
routes emit this kind with the SHA-256 and length they already observe, without
changing how they read the source.

`strong_identity_v1` owns a complete strong-identity SHA-256. Its canonical
preimage and digest encoding are defined by the Fast Full Rebuild contract.
The required `source_sha256` column remains a v5 structural compatibility slot
for this kind: it must exactly mirror `source_evidence_digest`, and consumers
must not interpret it as a source-content hash. The identity-only Worker route
populates both fields from the same strong-identity digest without reading any
source-body byte.

`strong_identity_prefix_v1` is diagnostic-only. It is not a valid durable kind
and cannot enter, validate, or publish in a v5 generation. Missing fields,
unknown kinds, non-lowercase or malformed digests, negative or non-integer
lengths, and any durable Evidence digest that contradicts `source_sha256` fail
closed.

Source Evidence is stored only on `assets`. It is semantically and structurally
separate from `reference_evidence`, which continues to identify where a graph
reference was observed and what it targets.

## Logical identity and inspection

The ordered logical-content hash for a v5 generation includes
`source_evidence_kind`, `source_evidence_digest`, and `source_length` for every
asset. Changing any one changes the generation's logical identity. Strict
candidate validation and published-generation inspection revalidate all three
fields before publication or query admission.

No Source Evidence value is inferred from a graph edge, Provider attempt,
prefix receipt, path, timestamp, or legacy row.

## v4 query compatibility

A published generation with `PRAGMA user_version=4` and schema identity
`external-fact-staging-v4` remains admissible only through version-aware
read-only generation and query validation. Its existing graph/query semantics
remain available. Readers expose canonical absence for the three v5 fields;
they do not fabricate or backfill Source Evidence and do not rewrite the v4
database, manifest, or active pointer.

Publication control documents accept either the v4 or v5 staging identity when
validating an existing immutable generation. Newly created candidates and new
publication manifests always use v5.

## Migration and baseline admission

An incremental candidate may attach only a validated v5 baseline. Selecting a
v4 baseline fails before any baseline row is copied with the stable code
`source_evidence_full_rebuild_required`. The failure does not change the v4
database, manifest, active pointer, pinned readers, query availability, or any
production result/lifecycle control artifact.

A complete Full Rebuild does not attach the v4 database. It may build and fully
validate a fresh v5 candidate while v4 remains active. The existing immutable
publisher copies and validates the v5 candidate before atomically replacing the
active pointer. Failure, cancellation, malformed Evidence, schema mismatch, or
publication uncertainty before that pointer switch leaves v4 active. Existing
readers pinned to the immutable v4 database remain valid after the switch.

Once v5 is active, v5-to-v5 incremental candidates continue to use the existing
read-only baseline, validation, rollback, and atomic publication rules. v4 and
v5 rows are never mixed in one candidate, and no generation is upgraded in
place.

## Scope boundary

This contract activates the identity-only Worker read boundary for `code_target`
and `opaque` records. It does not change ordinary/large YAML policy, Source
Epoch, the capacity governor, performance thresholds, user settings, or
extension UI. Those remain independent changes.
