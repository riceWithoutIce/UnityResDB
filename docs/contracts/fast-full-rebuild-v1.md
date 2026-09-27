# Full Rebuild Contract v1

Status: normative design contract. This document freezes the first
implementation boundary; it does not itself authorize a production rebuild or
change any runtime behavior.

## 1. Purpose and authority

Full Rebuild v1 is the single user-facing path for creating a queryable,
source-bound generation. Its internal implementation retains the historical
Fast receipt/schema identities as a compatibility boundary; those identities
are not a second user-facing mode. The route preserves source immutability,
fail-closed validation, failure-atomic publication, cancellation, cleanup, and
compatibility with an already published generation.

Forensic Capture is a separately selected diagnostic path. It may perform
stronger per-file content capture and review, but its command, profile, result
identity, telemetry, and performance ownership are distinct. Fast MUST NOT
silently fall back to Forensic Capture, and Forensic Capture MUST NOT be used
as Fast performance evidence.

The first Full Rebuild product target is a technically valid rebuild in
`<=600s`. Approximately five minutes is a later optimization target, not a
first-release gate. Correctness, safety, publication, cancellation, and
resource-ownership failures remain hard failures regardless of elapsed time.

The contract is versioned as `full-rebuild-v1`. Implementations MUST
preserve the field meanings and invariants below. Any incompatible change
requires a new contract revision and an explicit migration boundary.

## 2. Command, profile, and result identity

The implementation exposes one Full Rebuild identity. The historical Fast
receipt names remain an internal compatibility boundary, not a second mode:

| Dimension | Full Rebuild v1 | Forensic Capture |
| --- | --- | --- |
| command identity | `full_rebuild_v1` | `forensic_capture_v1` |
| profile identity | `fast_full_rebuild_profile_v1` (compatibility receipt) | `forensic_capture_profile_v1` |
| result identity | `full_rebuild_result_v1` under `full_rebuild_coverage_v1`; `fast_full_rebuild_result_v1` remains the compatibility receipt | `forensic_capture_result_v1` |
| performance owner | Full Rebuild product target | diagnostic measurement only |
| source policy | class-specific minimum reads below | explicit diagnostic capture |

The command MUST bind one canonical scope, configuration identity, source
epoch, generation policy, and capacity profile before work begins. A result
MUST state its command/profile/result identities and MUST be rejected when any
identity is missing, malformed, or inconsistent. A Full Rebuild result MUST
never be relabelled as Forensic, and a Forensic result MUST never satisfy the
Full Rebuild performance gate.

## 3. Resource classes and source-read matrix

Classification is deterministic, allowlisted, and recorded before Facts are
promoted. Unknown extensions, ambiguous classification, invalid encoding where
encoding is required, or an unavailable required identity MUST fail closed.

| Resource class | Full Rebuild source read | Evidence kind | Digest and stability owner |
| --- | --- | --- | --- |
| ordinary allowlisted Unity YAML | one source stream for strict UTF-8 validation, Parser input, content SHA-256, and stability evidence | `content_sha256_v1` | the combined source route owns the complete digest; final strong identity confirms the same file |
| `.cs`, `.shader`, `.lua` `code_target` | no source body read | `strong_identity_v1` | strong file identity owns stability; Lua body, dynamic references, and configuration references are not parsed |
| `.luac`, ordinary binary, and other non-parseable `opaque` | no complete source read | `strong_identity_v1` | strong file identity owns stability |
| opaque or identity-only with unavailable complete strong identity | fail the Fast route closed; a diagnostic-only prefix probe may read at most 65,536 bytes | no valid-generation Evidence kind; diagnostic receipt `strong_identity_prefix_v1` only | the diagnostic receipt records the bounded prefix and available identity inputs but cannot validate a record or candidate |
| `.meta` | one stream for structured parsing and complete content SHA-256 | `content_sha256_v1` | complete `.meta` digest plus final strong identity |
| large Unity YAML | no parser/v4 read in v1; strong identity and `.meta` only | `strong_identity_v1` | the deferred route owns identity stability; query completeness is `unknown` with reason `large_yaml_policy_disabled` |

The source route MUST NOT perform a second complete read merely to duplicate
hashing or stability confirmation. Strong identity checks MUST happen at the
opened handle/path boundary and again as the final stability check where the
route requires it. A prefix probe MUST be bounded, counted, and marked as a
diagnostic failure receipt. It MUST NOT be presented as a complete content
digest, appear in a valid generation record, or permit candidate publication.

Fast MUST preserve complete graph semantics. Skipping a source body is allowed
only for the explicit identity-only or opaque classes above; it MUST NOT skip
required `.meta` parsing, GUID ownership, dependency evidence, or final
identity validation.

## 4. Evidence and Fact ownership

Each new generation record MUST contain the common fields:

- `source_evidence_kind`;
- `source_evidence_digest`; and
- `source_length`.

`source_evidence_kind` MUST be one of the versioned kinds accepted by the
selected route. `source_evidence_digest` MUST be the lowercase digest defined
by that kind, and `source_length` MUST be the observed source length at the
same evidence boundary. A missing, unknown, mismatched, or degraded field is
not a best-effort result: the record or generation MUST fail closed.

The valid-generation digest kinds have the following exact definitions:

- `content_sha256_v1` is SHA-256 over the exact complete content byte stream,
  from byte offset zero through end of file, with no decoding, BOM removal,
  newline normalization, or other transformation. The digest is encoded as
  exactly 64 lowercase hexadecimal ASCII characters. Ordinary and large Unity
  YAML source Evidence and complete `.meta` Evidence use this definition.
- `strong_identity_v1` is SHA-256 over the exact UTF-8 encoding, without BOM,
  of the following domain-separated canonical preimage. Every line ends in one
  LF byte (`0a`), including the final line; no CR, padding, or extra whitespace
  is allowed:

  ```text
  resdb-strong-identity-v1
  volume_serial=<unsigned-base10>
  file_id=<32-lowercase-hex>
  creation_time_utc_ticks=<signed-base10>
  last_write_time_utc_ticks=<signed-base10>
  change_time_utc_ticks=<signed-base10>
  source_length=<nonnegative-base10>
  delete_pending=<0-or-1>
  ```

  Decimal zero is `0`; all other decimal integers have no leading zero and no
  leading plus sign. `file_id` is the 128-bit Windows `FileIdInfo` value encoded
  as the existing strong signature's high 64 bits followed by low 64 bits,
  each as 16 lowercase hexadecimal characters. The remaining fields are the
  same strong signature inputs frozen by `external-source-parser-v1`: unsigned
  volume serial, `FileBasicInfo` creation/last-write/change times,
  `FileStandardInfo` file length, and delete-pending state. The resulting
  SHA-256 is encoded as exactly 64 lowercase hexadecimal ASCII characters.

`strong_identity_prefix_v1` is not a valid-generation Evidence kind. When a
complete strong identity is unavailable, Fast MUST fail closed and MAY retain
one bounded diagnostic receipt. The probe is exactly the first
bytes returned from offset zero before EOF or read failure, capped at 65,536
bytes. `prefix_length` records that actual count, including zero; it is never a
file-length estimate. The receipt digest is SHA-256 over the exact UTF-8
encoding, without BOM, of this canonical preimage, with one LF after every
line:

```text
resdb-strong-identity-prefix-v1
prefix_length=<unsigned-base10-0-through-65536>
prefix_sha256=<64-lowercase-hex>
volume_serial=<unsigned-base10-or-absent>
file_id=<32-lowercase-hex-or-absent>
creation_time_utc_ticks=<signed-base10-or-absent>
last_write_time_utc_ticks=<signed-base10-or-absent>
change_time_utc_ticks=<signed-base10-or-absent>
source_length=<nonnegative-base10-or-absent>
delete_pending=<0-or-1-or-absent>
```

`prefix_sha256` hashes exactly the `prefix_length` bytes with no transformation.
Each unavailable identity field uses the literal ASCII token `absent`; available
numbers and booleans use the canonical encoding defined for
`strong_identity_v1`. The receipt digest is exactly 64 lowercase hexadecimal
ASCII characters. This receipt may explain the failure, but MUST NOT be copied
into `source_evidence_kind` or `source_evidence_digest`, validate a Fact, make a
generation valid, or authorize publication.

`.meta` retains a real complete content SHA-256 even when the source is
identity-only or opaque. Source and `.meta` evidence MUST remain separately
owned so a source route cannot accidentally substitute a meta digest or a
path-only observation.

Facts are provisional while source, `.meta`, parser, identity, and graph
validation remain outstanding. Provisional Facts MUST be isolated from the
active generation and MUST NOT be returned as published Facts. Only after the
final source/meta validation succeeds may one transaction promote the complete
candidate for publication. Any failed, cancelled, or incomplete validation
MUST roll back or discard provisional Facts and preserve the previous active
generation.

## 5. Source Epoch and convergence

The build MUST establish one source epoch before creating the candidate:

1. start Watcher observation before the initial lightweight Inventory;
2. capture the canonical scope and configuration binding;
3. perform the initial lightweight Inventory using paths, classification keys,
   and compact strong identities without reading source or `.meta` content;
4. build and validate the candidate while coalescing Watcher events by path;
5. finish with a lightweight Inventory using the same zero-content scope and
   identity rules;
6. compare the initial and final inventories and the coalesced event set; and
7. publish only after the epoch has converged and the final validation succeeds.

The initial and final lightweight Inventory MUST compare paths, classification
keys, and compact strong identities. Each Inventory MUST read exactly zero source
content bytes and exactly zero `.meta` content bytes. Capturing identity through
metadata or handle information is allowed, but neither Inventory may
open or reuse a content stream, parse `.meta`, probe a source prefix, compute
content Evidence, or invoke a class-owned Parser route.

Watcher events and identity differences mark their paths dirty. If a dirty path
requires classification, `.meta` parsing, or Evidence refresh, the next bounded
convergence round MUST return that path to its owned route before the following
lightweight Inventory. Content work belongs to that route and is measured there;
it MUST NOT be moved into either Inventory as an Evidence shortcut. Publication
requires the next zero-content Inventory and Watcher comparison to prove that
the round converged.

At most three bounded convergence rounds are allowed. Each round MUST use a
bounded quiet window and MUST stop waiting when the window is satisfied. A
Watcher overflow, source drift, scope/configuration drift, inability to prove
inventory equality, or non-convergence after the allowed rounds MUST fail
closed. The implementation MUST NOT extend the round limit indefinitely,
silently reduce scope, or publish a partial candidate.

The terminal epoch outcomes MUST remain distinguishable: converged and
published; cancelled with owned staging cleaned; failed with the prior
generation preserved; or blocked when cleanup, evidence, or termination cannot
be proven. A converged epoch without a valid candidate is not a successful
Fast result.

### Internal Worker gate

The internal Fast Worker boundary uses the strict canonical
`resdb-index-worker-fast-handoff-v1` handoff. It is independent from
`resdb-index-worker-request-v3`; the existing v3 schema and its Service-built
Manifest semantics remain unchanged. The Fast handoff binds the job, Worker
launch, generation, project, scope, configuration, roots, excludes,
classification policy, attempt settings, execution profile, and Source Epoch
binding. It MUST NOT contain a prebuilt Manifest or Manifest receipt.

After convergence and candidate validation, the Worker durably writes the
canonical `resdb-source-epoch-worker-receipt-v1` receipt. The receipt binds the
exact Fast handoff digest, convergence proof, final zero-content Inventory,
candidate identity, and bounded aggregate counters. Publication MUST reread
the handoff and receipt, revalidate the frozen binding and cancellation state,
and reject missing, malformed, noncanonical, replaced, or mismatched evidence
before changing the active generation. A post-commit recovery is successful
only when the same handoff, receipt, proof, candidate, and active generation
close exactly.

This internal boundary does not activate a Window, CLI, MCP, external-control,
or automatic-maintenance Fast command. Activation and the final user-facing
Fast result remain a separate integration decision.

The production-shaped internal session starts one job-local Watcher before the
initial zero-content Inventory. It then builds its Manifest and candidate by
dispatching identity-only, ordinary YAML, and large YAML/v4 records through the
same route owners used by the existing Index Worker and through one bounded
Aggregator Writer. Focused validation supplies generated source inputs only;
it MUST NOT manufacture Facts, route results, or final identities.

Candidate completion alone does not grant publication authority. The session
MUST close its Watcher, route resources, and Writer, and the Worker MUST verify
the owned candidate marker and reparse-free staging boundary before writing the
receipt or publishing. A termination or ownership uncertainty on an otherwise
successful path produces `blocked`. Cleanup and disposal failures on an already
failed or cancelled path remain bounded cleanup evidence and MUST NOT replace
the initiating terminal outcome or reason.

## 6. Global capacity and routing

One Worker-process Global Capacity Governor MUST own admission for:

- `metadata_io`;
- `content_stream`;
- `parser`; and
- `memory`.

The governor is the single authority for these budgets. Worker and Parser
counts MUST NOT be independently exposed as user settings, and a nested route
MUST NOT bypass the governor or create an unbounded queue. Admission,
acquisition, release, cancellation, and rollback MUST be observable as bounded
diagnostics without changing correctness semantics.

The first version MUST keep an ordinary source-heavy lane mutually exclusive
with a large-YAML session. The existing large Unity YAML v4 isolated strategy
remains the owner of its route, limits, and parser behavior while producing the
common `content_sha256_v1` source Evidence. This contract may define the common
capacity and telemetry boundary, but it MUST NOT redesign, expand, or activate
that strategy.

The single SQLite Writer, bounded FactBatch/backpressure, single Worker
publication ownership, rollback, cleanup, cancellation, and old-generation
continuity remain mandatory. Capacity pressure MUST fail closed or apply the
existing bounded cancellation policy; it MUST NOT publish partial Facts.

## 7. Generation and schema transition

The canonical `full_rebuild_v1` request uses coverage policy
`full_rebuild_coverage_v1`, handoff `resdb-index-worker-fast-handoff-v2`,
Source Epoch receipt `resdb-source-epoch-worker-receipt-v2`, terminal result
`full_rebuild_result_v2`, SQLite staging `external-fact-staging-v6` (user
version 6), coverage schema `full_rebuild_coverage_v1`, generation manifest
`unity-resdb-external-generation-v2`, and active pointer
`unity-resdb-external-active-v2`. The canonical handoff hash binds the policy
to the source scope; the receipt, result, candidate metadata, generation
manifest, active pointer, and read-only query opening must agree. Unknown or
mixed identity pairs fail closed.

For this policy, `valid_complete` means all enabled providers and required
source-epoch, identity, integrity, and publication checks completed. The only
permitted incomplete resource is positively classified large Unity YAML with
an exact `unity_yaml_deferred_v1` failed attempt and
`large_yaml_policy_disabled` reason, zero provisional/committed Facts, and
`completeness=unknown`. It contributes identity and permitted `.meta` evidence,
not fabricated outgoing edges. An ordinary-provider failure, stale identity,
other unknown state, or unsupported policy cannot produce policy-scoped
`valid_complete`; a scoped candidate is a fresh full candidate and never
uses an old-policy incremental baseline.
An in-scope source lacking required `.meta` identity is a Full Rebuild failure,
including when detected by the initial Manifest or a later dirty-path
observation. It cannot be skipped, counted as excluded, or treated as deferred
large YAML. The previous active generation remains unchanged and owned
candidate state is aborted and cleaned.

The query response for this policy is version 2 and names the coverage policy.
Global `analysis_complete` is false while deferred outgoing relations exist.
Each Search/Get result may still be complete for identity lookup. Dependencies
is incomplete when a deferred source must be expanded within the requested
depth; References is incomplete for any target while deferred outgoing edges
could be missing. The affected result carries
`large_yaml_policy_disabled` in `incomplete_reasons`. A query unrelated to
deferred outgoing relations may be complete when its required coverage is
proven; the generation status alone never proves query-level completeness.
The Editor response reader dispatches explicitly by `query_schema_version`.
Version 1 retains its exact member sets and candidate-status completeness
meaning. Version 2 requires `coverage_policy=full_rebuild_coverage_v1` and
`valid_complete`, plus exact per-result `analysis_complete` and
`incomplete_reasons` members. A complete result has no reasons; an incomplete
graph result names exactly `large_yaml_policy_disabled`. Search/Get identity
results are complete even when the generation-wide graph is not. Unknown or
mixed schema/policy/member combinations are rejected before presentation.

Existing `external-source-coverage-v1` SQLite v4/v5 generations, v1
generation controls, and v1 query responses retain their original meanings
and read-only compatibility. Their immutable receipts are not relabelled or
upgraded in place.

Old generations remain read-only compatible. A reader MUST continue to serve a
valid old generation without pretending it contains new Evidence fields.

Automatic maintenance scheduled after a scoped publication MUST reuse the
scoped Full Rebuild handoff/session/publication path and retain
`full_rebuild_coverage_v1`. It MUST fail closed before publication when the
policy cannot be resolved or a scoped candidate is incomplete; it MUST NOT
fall back to `external-source-coverage-v1` output or relabel an old
generation. A fresh scoped candidate is allowed, but path-scoped incremental
efficiency MUST NOT be claimed when the complete scope is rebuilt.

The canonical Worker MUST publish `resdb-index-worker-phase-timing-v1` after
its terminal result. The receipt binds the source handoff hash, Worker launch
identity, terminal result hash, terminal outcome, and published generation.
Phase totals are exact, use the measured monotonic frequency, and omit
unentered phases explicitly; nested diagnostic intervals are not added to
the phase total. Service timing marks `worker_wait` complete only after the
validated canonical terminal result converges, including automatic scoped
work. Missing or invalid Worker diagnostics remain diagnostic failures and do
not replace the initiating indexing outcome.

Old and new Evidence schemas MUST NOT participate in one incremental
generation. When the first new-schema Fast Full Rebuild is requested, the
candidate MUST be built under the new schema from a complete scope and MUST be
published through one atomic candidate switch. Mixing old Evidence records with
new Evidence records, backfilling missing fields with guesses, or mutating the
active generation in place is forbidden.

Publication MUST retain the existing same-volume atomic replacement,
generation identity, integrity checks, and fail-closed recovery rules. Until
the new candidate is completely validated and atomically published, the old
generation remains the only readable active generation. On failure or
cancellation, staging, temporary databases, streams, and queue waiters MUST be
released according to ownership, and the old generation MUST remain intact.

## 8. Telemetry and diagnostic ownership

Fast results MUST expose enough bounded telemetry to distinguish the cost of
metadata handling, source evidence, ordinary YAML parsing, large-YAML routing,
Fact promotion, SQLite publication, capacity waits, convergence rounds, and
cleanup. Inclusive and exclusive wall time MUST be distinguishable; nested
intervals MUST NOT be added together as if they were independent elapsed time.

Telemetry MUST be aggregate, bounded, and free of source paths, source content,
downstream identity, machine identity, user identity, process identifiers, or
unbounded logs. Forensic Capture telemetry belongs only to the Forensic result
identity and MUST NOT be silently merged into Fast product metrics.

Any timing or counter value that cannot be proven from an observed boundary
MUST be omitted or marked invalid. A missing receipt, malformed receipt,
counter regression, or identity mismatch MUST make the measurement unusable;
it MUST NOT make an otherwise incorrect rebuild appear faster or successful.

## 9. Performance and projection gate

Before another real representative Full Rebuild, the implementation MUST pass
a synthetic and projection gate. The minimum planning matrix is:

- identity-only concurrency `1/2/4/8`;
- ordinary YAML concurrency `1/2/4`;
- the existing four-Parser large-YAML regression; and
- a mixed synthetic workload.

A sanitized suffix/size histogram MAY be derived from an existing Dataset
JSONL, but the projection MUST NOT reopen source files merely to construct the
histogram. The projection MUST state its source snapshot, assumptions, route
mix, confidence/uncertainty, and whether correctness fixtures passed.

Only a projection of `<=600s`, with all correctness and safety gates passing,
may be proposed for a separately authorized real Full Rebuild. A projection
above `600s` and at most `750s` returns to focused optimization of the largest
measured cost. A projection above `750s` returns to architecture work and MUST
NOT trigger a real-project rerun. No projection, benchmark, or timing result
constitutes User authorization by itself.

Correctness failure, source drift, capacity violation, incomplete cleanup,
publication uncertainty, or invalid Evidence blocks the performance decision
regardless of the projected time.

## 10. Extension-policy direction

Future user-facing extension policy MAY allow a reviewed, versioned allowlist
extension for additional source classes. Such an extension MUST define its
classification, source-read policy, Evidence kind, digest owner, stability
check, parser/graph obligations, capacity cost, and migration behavior before
it is enabled.

An extension MUST NOT be inferred from a filename alone, silently broaden the
ordinary YAML allowlist, enable dynamic Lua/configuration parsing, or weaken a
fail-closed unknown/degraded outcome. User configuration and UI are outside
this v1 contract and are not implemented by this document.

## 11. Required acceptance evidence

An implementation claiming conformance MUST provide, at minimum:

- versioned command/profile/result identities and strict field validation;
- deterministic class/read/Evidence fixtures, including unknown and degraded
  cases;
- source-epoch ordering, watcher overflow, bounded-round, quiet-window, drift,
  cancellation, and non-convergence evidence;
- governor admission/release, ordinary/large-YAML exclusion, backpressure,
  rollback, and cleanup evidence;
- old-generation compatibility and first new-schema atomic-switch evidence;
- bounded telemetry with explicit inclusive/exclusive semantics; and
- synthetic matrix and projection results showing the correctness decision and
  the path toward, or away from, a separately authorized real run.

No document, benchmark, or focused fixture in this contract authorizes Unity,
representative source access, deployment, Full Rebuild, or Forensic Capture.
