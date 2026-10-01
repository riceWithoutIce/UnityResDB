# Full Rebuild Contract v2: Unity Import and Meta Coverage

Status: normative design decision, not activated. This document defines an
incompatible successor to [Full Rebuild Contract v1](fast-full-rebuild-v1.md).
It does not itself authorize implementation, Runtime deployment, Dataset capture, or
another representative-project Full Rebuild. Until a versioned implementation
and its readers are accepted, `full_rebuild_coverage_v1` retains its exact v1
missing-meta failure and query semantics.

## 1. Authority and unchanged boundaries

Full Rebuild remains the single user-facing indexing path. This revision
changes two v1 boundaries together: absent/conflicted `.meta` coverage and
the source-change authority during a rebuild. Unity owns import timing,
`.meta`/GUID import semantics, and `AssetPostprocessor.OnPostprocessAllAssets`;
ResDB owns one initial scope inventory, indexing, and a durable queue of Unity
callback observations. The v1 operating-system Watcher, final Inventory,
quiet window, and multi-round global convergence rules do not apply to v2.
All other v1 requirements remain in force: frozen scope and configuration,
per-source identity and stability, ordinary YAML correctness, large-YAML
deferral, cancellation, single-Worker ownership, integrity checks,
failure-atomic publication, cleanup, old-generation continuity, and the first
product target of `<=600s`.

The new coverage identity is `full_rebuild_coverage_v2`. It MUST be bound to
the canonical request/handoff, Source Epoch receipt, terminal result, candidate,
generation manifest, active pointer, and query response. The existing
`full_rebuild_coverage_v1` identity, receipts, and generations MUST NOT be
relabelled or rewritten. A v2 build starts from a fresh full candidate; it
MUST NOT use a v1 generation as an incremental baseline. The exact wire-schema
revisions and reader dispatch for v2 MUST be frozen and validated end to end
before this policy is activated; a v1 schema or reader MUST NOT silently accept
the new meanings.

The frozen wire pairs are:

| Boundary | v1 identity/schema (unchanged) | v2 identity/schema |
| --- | --- | --- |
| canonical command | `full_rebuild_v1` | `full_rebuild_v2` |
| Worker handoff | `full_rebuild_coverage_v1` / `resdb-index-worker-fast-handoff-v2` | `full_rebuild_coverage_v2` / `resdb-index-worker-fast-handoff-v3` |
| Source Epoch receipt | `full_rebuild_coverage_v1` / `resdb-source-epoch-worker-receipt-v2` | `full_rebuild_coverage_v2` / `resdb-source-epoch-worker-receipt-v3` |
| terminal result | `full_rebuild_result_v1` / `full_rebuild_result_v2` | `full_rebuild_result_v2` / `full_rebuild_result_v3` |
| candidate database | `external-fact-staging-v6` / SQLite user version `6` | `external-fact-staging-v7` / SQLite user version `7` |
| generation manifest | `unity-resdb-external-generation-v2` | `unity-resdb-external-generation-v3` |
| active pointer | `unity-resdb-external-active-v2` | `unity-resdb-external-active-v3` |
| query response | `full_rebuild_coverage_v1` / `query_schema_version=2` | `full_rebuild_coverage_v2` / `query_schema_version=3` |

The v2 receipt, terminal result, candidate database, generation manifest and
active pointer carry `conflicted_meta_skipped_count`, a maximum of 32 sorted
project-relative `conflicted_meta_paths`, and an explicit
`conflicted_meta_paths_truncated` flag. The exact count is authoritative when
the bounded path list is truncated. These members are absent from v1 wires.
The v2 handoff and Source Epoch receipt MUST bind the initial inventory and
durable callback observation fence. A v2 receipt MUST NOT claim the v1 final
Inventory or global convergence proof. The Editor-to-Service queue protocol,
its ownership, and the v2 reader dispatch MUST be versioned and validated
before activation; a v1 receipt or reader cannot stand in for them.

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
path/existence observations in the initial inventory or Unity callback queue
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

## 4. Initial inventory and Unity import updates

Before the one-time lightweight Inventory, ResDB MUST establish a project-local,
durable observation fence for Unity's `OnPostprocessAllAssets` callbacks. The
Editor producer records normalized, in-scope imported, deleted, and paired
moved asset paths, including imports caused by `.meta` changes when Unity
reports them, without resolving final GUIDs or reading source content in the
callback. The contract does not assume Unity supplies a standalone `.meta`
path. The fence and subsequent observations must survive the Editor-to-Service/
Worker process boundary and a Service
restart. Callback records are path hints, not validated Facts.

Full Rebuild MUST own the single index execution slot, freeze the canonical
scope/configuration, and enumerate that scope once to create its initial
Inventory. The Inventory records paths, classification keys, and compact strong
identities, including transient `.meta` presence/identity for excluded paths;
it reads zero source or `.meta` content bytes. The Manifest and candidate MUST
derive from this same inventory, not a second independent scope enumeration.
The normal source routes then perform required `.meta` parsing, Evidence,
per-source stability, Fact, and graph validation. A source whose required
identity changes while its route is being validated cannot contribute an
unverified record: the route MUST fail closed rather than publish mixed or
borrowed Facts. Scope/configuration drift, cancellation, ownership uncertainty,
and candidate validation failures retain distinct fail-closed outcomes.

Unity callbacks received during the rebuild are durably queued by path. They
MUST NOT start a second Worker, trigger another Inventory, extend the rebuild
with a quiet window or convergence round, or mutate its frozen candidate.
After a successful atomic baseline publication, the existing incremental
route processes queued observations serially against the new v2 generation.
A callback may be acknowledged or removed only after its incremental outcome
is durably accepted. On rebuild failure or cancellation, the previous active
generation and queued observations remain intact; an incompatible old-policy
generation MUST NOT consume them as if it were v2. Known queue loss,
corruption, or ownership uncertainty before publication blocks a successful
baseline result. A later queue failure cannot be reported as caught up.

A `.meta` creation, deletion, or conflict repair/introduction after the
initial Inventory belongs to that queued update path, not to a new rebuild
round. That path MUST re-evaluate the affected source under v2 policy and
atomically replace or remove its identity, Facts, edges, exclusion count, and
bounded diagnostics. The baseline
generation represents the validated initial inventory; it does not claim to
be an instantaneous snapshot of the live source tree or to include Unity
imports still queued. No operating-system FileSystemWatcher, periodic source
polling, offline diff reconstruction, or inference from missing callbacks may
be used as a fallback. Unity may defer import while unfocused or closed; a
later Unity import callback is the update signal. A user-requested Full
Rebuild remains the explicit recovery path for suspected missed imports.

V2 timing MUST distinguish the one-time Inventory, class-owned routes,
publication, queue wait, and post-publication incremental work. It MUST NOT
report v1 convergence-round or quiet-window measurements as v2 rebuild work,
or add nested Worker and Service intervals into one elapsed total.

## 5. Publication and query truthfulness

Under `full_rebuild_coverage_v2`, `valid_complete` means every resource
eligible in the frozen initial inventory completed its required routes and all
per-source identity, integrity, and publication checks passed. It does not
mean that Unity imports received after the observation fence have already
been applied. Silent missing-meta files are outside that eligible set. A
proven conflicted-meta exclusion and the existing large-YAML deferral are the
only permitted baseline coverage omissions; both MUST be represented by
distinct versioned evidence. Neither may be mistaken for a parser, I/O,
identity, or publication failure.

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
The v2 query response and Project Control status MUST separately expose known
Unity-update state as `caught_up`, `pending`, or `unavailable`. `caught_up`
means only that all durably observed callbacks through the reported queue
watermark have accepted terminal incremental outcomes; it is not a guarantee
that Unity has imported every external filesystem change. While updates are
`pending` or `unavailable`, ordinary queries may read the published immutable
generation but MUST NOT claim it reflects the latest known Unity imports;
`require_fresh` MUST fail closed. Relation `analysis_complete` describes the
published generation's coverage and MUST NOT be substituted for this separate
freshness state. A successful baseline publication with pending updates MUST
be shown as published and catching up, not as fully current.

Publication remains atomic: the prior active generation stays readable until
the entire v2 baseline candidate, coverage evidence, diagnostics, and query
identity are validated and switched together. A failure or cancellation before
that switch cannot publish a candidate or change the active pointer. Queued
incremental maintenance on a v2 generation MUST preserve v2 policy and these
exclusion semantics; it cannot fall back to v1, start an automatic full rebuild,
or silently restore excluded records.

## 6. Acceptance before activation

The implementation and frozen verification must cover at least:

- absent `.meta` across ordinary YAML, identity-only, opaque, and large-YAML
  sources: no source read, record, Fact, edge, counter, or user warning;
- a directory without `.meta` whose descendant has valid `.meta`;
- a recognizable conflict: affected source excluded, bounded completion
  diagnostic emitted, and unaffected sources published;
- malformed, ambiguous, unreadable, and unstable `.meta` cases that are not
  proven conflicts: fail closed with the prior generation unchanged;
- callback ingress for imported, deleted, paired moved, and `.meta`-affected
  asset paths actually reported by Unity,
  with a durable Editor-to-Service fence, restart recovery, and queue ownership;
- one zero-content initial Inventory reused by Manifest/candidate construction,
  with no OS Watcher, second enumeration, quiet window, or convergence loop;
- callbacks during a rebuild retained without candidate mutation, then
  processed serially after publication; cancellation/failure retains the
  queue, and acknowledgement follows a durable incremental outcome;
- `.meta` creation, deletion, and conflict repair/introduction after the
  initial Inventory, including removal of stale incremental contributions;
- queue corruption/loss and per-source drift fail closed; pending or unavailable
  updates cannot satisfy `require_fresh` or a fully-current UI claim;
- query coverage with zero, one, and multiple excluded sources, both omission
  reasons together, negative lookup, pending-update freshness, and
  old-generation reader compatibility;
- cancellation, cleanup failure, and publication recovery without partial
  generation or mixed policy identities.

Focused fixtures do not constitute Unity, Runtime, representative-project,
performance, or Full Rebuild acceptance. A new representative run requires
separate admission and User authorization.

The v1 Section 9 requirement for a projection proven `<=600s` before a real
run does not carry into v2. Synthetic measurements and projection assumptions
remain required planning evidence, but representative-run admission uses a
documented risk judgment about correctness, ownership, resource headroom,
observability, cancellation, and the agreed stop boundary. An uncertain or
above-target projection is not by itself a prohibition or a performance pass.
The first product target remains a completed, correct Full Rebuild measured at
`<=600s`; a partial, cancelled, or failed run cannot satisfy it. No planning
evidence authorizes a real run without a separate User decision.
