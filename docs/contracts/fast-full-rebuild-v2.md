# Full Rebuild Contract v2: Meta Coverage

Status: normative design decision, not activated. This document defines an
incompatible successor to [Full Rebuild Contract v1](fast-full-rebuild-v1.md).
It does not authorize implementation, Runtime deployment, Dataset capture, or
another representative-project Full Rebuild. Until a versioned implementation
and its readers are accepted, `full_rebuild_coverage_v1` retains its exact v1
missing-meta failure and query semantics.

## 1. Authority and unchanged boundaries

Full Rebuild remains the single user-facing indexing path. This revision
changes only the treatment of absent and recognizably conflicted `.meta`
files, and the resulting coverage and query claims. All other v1 requirements
remain in force: frozen scope and configuration, source identity, ordinary
YAML correctness, large-YAML deferral, bounded Source Epoch, cancellation,
single-Worker ownership, integrity checks, failure-atomic publication, cleanup,
old-generation continuity, and the first product target of `<=600s`.

The new coverage identity is `full_rebuild_coverage_v2`. It MUST be bound to
the canonical request/handoff, Source Epoch receipt, terminal result, candidate,
generation manifest, active pointer, and query response. The existing
`full_rebuild_coverage_v1` identity, receipts, and generations MUST NOT be
relabelled or rewritten. A v2 build starts from a fresh full candidate; it
MUST NOT use a v1 generation as an incremental baseline. The exact wire-schema
revisions and reader dispatch for v2 MUST be frozen and validated end to end
before this policy is activated; a v1 schema or reader MUST NOT silently accept
the new meanings.

This policy does not change tracked project settings, roots, excludes, or the
meaning of Unity's `.meta` files. A file without `.meta` can still be read by
custom code using a path; it is simply outside ResDB's GUID-bound relation
index until it has usable `.meta` identity.

## 2. Missing `.meta`: silent exclusion

For an otherwise in-scope source with no corresponding `.meta` file, Full
Rebuild v2 MUST exclude that source before any source-content route. It MUST
NOT read or hash its body, create a generation/Dataset coverage record, assign
a GUID, emit Facts or edges, count it as a deferred/failed/skipped resource, or
show a missing-meta warning. It is outside the v2 indexable-resource
denominator. This rule applies to ordinary YAML, identity-only, opaque, and
large-YAML candidates alike.

The absence of a directory's `.meta` MUST NOT prune its descendants: each
descendant with usable `.meta` is evaluated independently. Internal transient
path/existence observations needed to detect a subsequent `.meta` creation
are allowed, but they MUST NOT become published resource records or user-facing
missing-meta diagnostics. Diagnostic Dataset/Forensic contracts may retain
their historical `missing_meta` records; they do not define Full Rebuild v2
coverage and MUST NOT be silently rewritten by this decision.

## 3. Conflicted `.meta`: diagnosed exclusion

A source whose `.meta` contains a recognizable version-control conflict marker
sequence, including competing GUID content, MUST be excluded together with
that `.meta` from candidate identity, Facts, and edges. Full Rebuild MUST NOT
guess or select a GUID, borrow a previous generation's record, or promote
provisional Facts for the affected source. Other indexable resources continue
through their normal validation and publication path.

The conflict classification MUST be deterministic and narrower than a generic
parse failure. An unrecognized malformed `.meta`, duplicate/ambiguous GUID
without a proven conflict-marker sequence, source or `.meta` I/O failure,
identity instability, ownership uncertainty, and other validation errors
retain the v1 fail-closed behavior. The implementation MUST NOT reclassify
these failures as conflicts merely to finish a rebuild.

A successful run with conflict exclusions MUST report the exact excluded count
and a bounded, project-relative list of affected paths in its terminal
diagnostics and Project Control completion view or log. If the list is
truncated, the count and truncation must remain explicit. Diagnostics MUST NOT
expose absolute machine paths or source/meta contents. No unbounded log or
unbounded receipt is permitted.

## 4. Source Epoch and change handling

The initial and final zero-content inventories and Watcher observations MUST
account for `.meta` presence and identity, including paths that are currently
excluded. A newly created `.meta` makes its source eligible for the owned
route; a removed `.meta` removes any candidate record and all of its stale
Facts and edges. A conflict repaired during the run returns to the ordinary
route; a newly conflicted `.meta` leaves that route and enters the diagnosed
exclusion set. Each change requires the existing bounded dirty-path
reconciliation and final convergence proof.

The inventory may retain transient existence/identity state for these paths
without reading content. It MUST NOT hide a changed `.meta` behind the silent
missing-meta rule, publish mixed source epochs, or leave records from an older
identity. If the final state cannot be proven within the bounded rounds, the
run fails closed and preserves the previous active generation. Cancellation,
Watcher overflow, scope/configuration drift, and cleanup uncertainty retain
their existing terminal outcomes.

## 5. Publication and query truthfulness

Under `full_rebuild_coverage_v2`, `valid_complete` means every resource
eligible under this policy completed its required routes and all epoch,
identity, integrity, and publication checks passed. Silent missing-meta files
are outside that eligible set. A proven conflicted-meta exclusion and the
existing large-YAML deferral are the only permitted coverage omissions; both
MUST be represented by distinct versioned evidence. Neither may be mistaken
for a parser, I/O, identity, or publication failure.

Conflict exclusions do not block publication of an otherwise valid candidate,
but they make generation-wide relation coverage incomplete. The generation and
query responses MUST expose `analysis_complete=false` and a distinct
`conflicted_meta_skipped` reason whenever such exclusions exist. Existing
`large_yaml_policy_disabled` remains separate; both reasons may apply. In
particular, a References result for any target MUST NOT claim completeness
while excluded sources could contain outgoing references. Search, Get, and
Dependencies may claim completeness only for the exact result whose required
identity and relation coverage can be proven independently of the excluded
sources. A negative lookup MUST NOT imply that an excluded source or its GUID
does not exist. No query may fabricate edges or silently substitute old Facts.

The v1 query response's exact member and reason rules remain unchanged. A v2
query response MUST identify the v2 coverage policy, distinguish conflict
exclusion from large-YAML deferral, and use a separately versioned schema and
strict reader dispatch. A reader that cannot recognize the v2 identity and
completeness evidence MUST reject it rather than present it as complete.

Publication remains atomic: the prior active generation stays readable until
the entire v2 candidate, coverage evidence, diagnostics, and query identity
are validated and switched together. A failure or cancellation before that
switch cannot publish a candidate or change the active pointer. Automatic
maintenance on a v2 generation MUST preserve v2 policy and these exclusion
semantics; it cannot fall back to v1 or silently restore excluded records.

## 6. Acceptance before activation

The implementation and frozen verification must cover at least:

- absent `.meta` across ordinary YAML, identity-only, opaque, and large-YAML
  sources: no source read, record, Fact, edge, counter, or user warning;
- a directory without `.meta` whose descendant has valid `.meta`;
- a recognizable conflict: affected source excluded, bounded completion
  diagnostic emitted, and unaffected sources published;
- malformed, ambiguous, unreadable, and unstable `.meta` cases that are not
  proven conflicts: fail closed with the prior generation unchanged;
- `.meta` creation, deletion, and conflict repair/introduction during Source
  Epoch, including removal of stale candidate contributions;
- query coverage with zero, one, and multiple excluded sources, both omission
  reasons together, negative lookup, and old-generation reader compatibility;
- cancellation, cleanup failure, and publication recovery without partial
  generation or mixed policy identities.

Focused fixtures do not constitute Unity, Runtime, representative-project,
performance, or Full Rebuild acceptance. A new representative run requires
separate admission and User authorization.
