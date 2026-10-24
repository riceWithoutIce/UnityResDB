# Full Rebuild Contract v2: Unity Import and Meta Coverage

Status: normative design with accepted source/generated implementation and declared
FixtureProject operational acceptance (TASK-065/066/067/074,2026-10-09).
Representative-project correctness/performance and release acceptance remain pending.
The 2026-10-13 candidate/publication durability clarification in section 5.1
is accepted design; its implementation and validation are pending. Earlier
accepted implementation does not constitute evidence for that new clarification.
The 2026-10-13 Manifest projection/exclusion extension in section 5.2 is also
accepted design; its implementation and validation are pending.
The 2026-10-16 ordinary YAML Provider/Fact lifecycle clarification in section
5.4 has accepted source/generated implementation under TASK-103 as of
2026-10-16: Functional PASS with explicitly accepted PARTIAL staged evidence.
Representative performance and release/consumer activation remain pending;
the task records the unchanged historical failure and evidence limitations.
Section 5.5 records the accepted event-handoff/path design for TASK-105;
implementation and generated/representative verification remain pending.
Section 5.6 records the accepted combined preparation/Writer design and
TASK-107 Attempt 4 implementation/generated verification (independent PASS /
COMPLETE). Operational activation and representative performance remain pending;
source/generated acceptance does not authorize deployment or another rebuild.
This document defines an incompatible successor to
[Full Rebuild Contract v1](fast-full-rebuild-v1.md). It does not itself authorize
Runtime deployment,Dataset capture or another representative Full Rebuild.
Historical `full_rebuild_coverage_v1` generations retain their exact v1 missing-meta
failure and query semantics; accepted v2 operation uses the distinct versioned wires
below. Fixture acceptance is not a blanket activation in other consuming projects.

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

Every canonical Full Rebuild command also carries one explicit positive finite
`stop_budget_milliseconds` value in the range `1..2147483647`. There is no
implicit default or unlimited form. `600000ms` remains the current performance
acceptance target and `300000ms` a later optimization target; crossing either
does not fail or cancel a build. `750000ms` is an explicit operational/fixture
choice, not a shipped default.

The stop budget begins at the durable lifecycle `ClaimUtc`. The handoff persists
that admission UTC and the derived Unix-millisecond deadline. Service downtime
and recovery consume the same budget; phases and processes cannot restart it.
UTC establishes the remaining duration at a process boundary, after which that
process uses only its local monotonic clock. Raw monotonic ticks are never
persisted or compared across processes. Expiry reports `stop_budget_expired`,
requests cooperative cancellation, and then uses the existing bounded cleanup
grace. Expiry itself is not successful terminal completion.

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

TASK-094's opt-in `development_validation/v2` memory policy changes only the
launch handoff envelope to `resdb-index-worker-fast-handoff-v4` and terminal
envelope to `full_rebuild_result_v4`. Command/coverage/result identities, Source
Epoch receipt, candidate, generation, active-pointer and query schemas keep the
table's meanings. The independent `memory_budget`/`memory_summary` and exact
numeric failure display follow Production Execution Profile section9.
Historical envelopes and results are not relabelled; actual project activation
and installed Runtime deployment remain separately authorized gates.

The v2 receipt, terminal result, candidate database, generation manifest and
active pointer carry bounded exclusion diagnostics. They include
`conflicted_meta_skipped_count`, a maximum of 32 sorted project-relative
`conflicted_meta_paths`, and an explicit `conflicted_meta_paths_truncated`
flag. The development v2 projection extension adds the same bounded shape for
`meta_projection_overflow`, using one count, at most 32 sorted project-relative
paths, and one `meta_projection_overflow_paths_truncated` flag.
Missing `.meta` remains a silent exclusion and has no user-facing count or
path sample. The exact counts are authoritative when a bounded path list is
truncated. These members are absent from v1 wires.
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

Explicit scope decision -2026-10-09: User retains `**/AIWork/**` as exclusion of
AIWork directory subtrees at every depth beneath configured roots. Root-level
and nested AIWork paths are equally excluded; substring names/ordinary files
containing that text are not implicitly excluded. This is an explicit configured
rule,not a global directory-name convention. TASK-076 must close settings/formal
binding/production scan/callback agreement before the paused TASK-075 adoption
is retried. This decision neither authorizes a source repair nor makes R6 support
that rule; previous Fixture acceptance and failed adoption remain unchanged.

TASK-076 responsibility/evidence alignment -2026-10-09: the cross-boundary move
requirement applies to v2 Unity import callback handling and serial incremental
application. The legacy Source Epoch OS watcher is not a v2 update authority.
Its known cross-exclusion rename defect remains recorded for the legacy route;
it must not become an implicit prerequisite to v2 acceptance or a reason to
restore watcher convergence. Current source dispatch and existing focused
evidence must establish that v2 does not start that watcher. Shared .NET settings
tests establish only their declared shared layer; acceptance of real Editor
settings requires execution of `UnityResDBSettings` in Unity. Local release,
Fixture installation/Editor evidence and representative admission remain
separate explicit stages; no prior FAIL is retroactively changed.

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

## 3.1 Bounded projection policy exclusion

The v2 projection extension permits one additional resource-level policy
exclusion: `meta_projection_overflow` when a valid `.meta` would exceed the
bounded projection limits. The current resource classifier treats otherwise
unhandled extensions as `opaque`; this task does not introduce an
`unsupported_resource` class. Overflow resources are excluded once, with no
retry, source-body fallback, raw-content retention, or unbounded log. Other
indexable resources continue through their normal route. The terminal result
and published generation MUST expose the exact bounded count and reason.

An unrecognized malformed `.meta`, ambiguous GUID, source or `.meta` I/O
failure, identity instability, ownership uncertainty, scope drift, candidate
validation failure, or publication failure is not a policy exclusion. It keeps
the existing fail-closed task-level outcome and MUST NOT be reclassified merely
to complete a rebuild.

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
The Manifest stage performs the required bounded `.meta` parse once and emits
the GUID, resource class, digest, and bounded external-object projection used
by downstream routes. Normal source routes consume that projection; they MUST
NOT reopen or reparse the `.meta` solely to reconstruct the same fields. Source
content still receives the required stability, Evidence, Fact, and graph
validation. A source whose required identity changes while its route is being
validated cannot contribute an unverified record: the route MUST fail closed
rather than publish mixed or borrowed Facts. Scope/configuration drift,
cancellation, ownership uncertainty, and candidate validation failures retain
distinct fail-closed outcomes.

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
proven conflicted-meta exclusion, `meta_projection_overflow`, and the existing
large-YAML deferral are the
permitted baseline coverage omissions; each MUST be represented by distinct,
bounded evidence. None may be mistaken for an unexpected parser, I/O, identity,
or publication failure.

Policy exclusions do not block publication of an otherwise valid candidate,
but they make generation-wide relation coverage incomplete. The generation and
query responses MUST expose `analysis_complete=false` and a distinct reason
(`conflicted_meta_skipped` or `meta_projection_overflow`) whenever such
exclusions exist. Existing
`large_yaml_policy_disabled` remains separate; multiple reasons may apply. In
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

Cancel targets the matching unfinished command, including a durable claim whose
Service status is missing or stale. Recovery adopts only the same job and
source-bound Worker launch identity; it does not launch a replacement Worker.
Terminal result evidence rejects a new Cancel and remains for the normal
completion/recovery path. A generation already switched active is never rolled
back by cancellation or cleanup.

## 5.1 Disposable candidate and durable publication - 2026-10-13

Full Rebuild does not promise recovery of an unfinished candidate, per-batch
durable progress, or resume from a persisted parsing/writing checkpoint. The
unpublished candidate is owned, rebuildable scratch state. Failure, cancellation
or loss of its Worker may discard that candidate under the existing ownership
and cleanup rules. This does not authorize deleting arbitrary project state or
automatically starting a replacement Full Rebuild.

Transactional atomicity and per-batch crash durability are distinct. Candidate
construction MUST retain bounded transactions, rollback/error propagation,
file-attempt isolation, strict content/identity/UTF-8 checks, Fact/Evidence
accounting and final coverage/graph validation. No incomplete file contribution
may become valid merely because the containing candidate is disposable. These
requirements do not demand a durable disk synchronization after every candidate
batch. The selected first implementation policy for an explicitly owned fresh
Full Rebuild candidate is `journal_mode=DELETE` and `synchronous=OFF`. Both
settings MUST be read back and verified before candidate work. This keeps the
rollback journal and healthy-process transactional semantics while omitting
per-batch disk synchronization. System crash or power loss may corrupt or lose
the candidate; it must be discarded, not reopened for resume. Rollback failure
also invalidates the candidate and must not permit publication. Do not select
this policy merely because a database has no baseline: other fresh databases
and shared incremental work retain their existing durable default. No global
setting, user option, WAL adoption or SQLite dependency upgrade is introduced.

SQL command/parameter reuse starts with the high-frequency provisional Fact
insert. Reusable commands belong to one database connection and its single
writer, are disposed with that owner, bind the current transaction on each use,
and assign every parameter including explicit SQL NULL on each execution.
Preserve SQL constraints, ordering, nullable meanings, accounting and file
contribution isolation; no process-wide command cache is introduced.

Before active publication, all writers must be quiesced and the candidate must
be complete under the declared coverage policy. The final generation database
and its bound manifest must be materialized, durably written and verified
before the active pointer is atomically switched. Required durability or
validation failure before the switch MUST leave the prior active generation
unchanged. A candidate must not depend on an unmaterialized journal/WAL or a
live writer connection once it becomes an immutable query generation. A
generation directory prepared before pointer activation is not an active index.

The existing publisher may satisfy this boundary through its durable copy,
manifest validation and pointer switch; no separate publisher or user-facing
fast/legacy path is required. Exact storage settings, connection closure,
durable-output order and failure evidence must be validated together before
activation. Fewer commits alone do not establish correctness or performance.

After the active pointer switches, cancellation or cleanup failure MUST NOT
discard or roll back the newly active generation. Full Rebuild completion means
both successful index publication and completed command convergence/cleanup.
Published-but-unclosed work is shown as "index active, task recovery required"
and uses the existing completion/recovery path, not another Full Rebuild.

This clarification applies to the fresh Full Rebuild candidate only. It does
not weaken durable Unity callback observations, incremental acknowledgement,
command/lifecycle evidence, published generation integrity or query truthfulness.
Adopting an already running same-identity Worker and converging a published
command remain supported; neither is reconstruction of a dead Worker's partial
candidate. Old Results and acceptance evidence remain immutable. During current
unreleased development no new partial-candidate migration/resume compatibility
is introduced.

Implementation acceptance must cover unchanged canonical/count/Evidence results
with writer-owned SQL command/parameter reuse; candidate failure/cancellation
and rollback with the prior generation intact; writer termination and complete
final database materialization; failure before active-pointer switch; and
published-but-unclosed recovery. Keep the existing two-parser/bounded-queue/
single-writer layout and producer batching disabled for the initial coherent
optimization. The selected policy and SQL reuse are design-approved, with
implementation/generated verification tracked in TASK-091. Writing this
clarification does not execute source repair or activate the policy in Runtime,
deploy a release, or authorize a real-project run.


## 5.2 Manifest projection reuse and bounded diagnostics - 2026-10-13

The Manifest projection is the single in-process source for downstream `.meta`
identity and external-object relation data during one baseline build. It carries
the GUID, resource class, `.meta` digest/length, and bounded external-object
fields required by the route. It MUST NOT retain raw `.meta` or source content.
The projection has explicit entry, edge, and byte limits; exceeding a limit is
the `meta_projection_overflow` policy exclusion and does not trigger a retry or
an unbounded fallback.

The hot path records exclusion state separately from user diagnostics. The
incremental store retains the minimal path/reason state required to replace or
remove an affected exclusion exactly; it MUST NOT load an unbounded path set
into memory. User-facing diagnostics retain at most 32 sorted project-relative
path samples and a truncation flag for each reason. The terminal result,
candidate evidence, generation manifest, and query coverage expose the
aggregate count and bounded samples once; no per-resource file log or exception
stack is permitted. Missing `.meta` remains silent and does not enter these
diagnostics.

This is a pre-activation v2 wire extension. Its producer, candidate, publisher,
query reader, and focused fixtures MUST be updated and validated together before
the policy is activated. Existing v1 wires and historical v1 generations remain
unchanged, and earlier v2 evidence does not prove this extension.

## 5.3 Manifest resource observation ownership - 2026-10-15

Accepted design; implementation and generated verification are tracked by
TASK-101 and remain pending. This clarification does not authorize deployment
or a representative run and does not establish a measured speedup.

One resource observation owns logical-to-physical path resolution and coordinates
the required source/meta reads and identity/stability checks. Deterministic
paths derived from frozen scope/root bindings may be resolved once for that
observation and passed to its readers. The validated bounded meta projection
remains the downstream source of GUID, digest and external-object data.

Checks may be consolidated only after their existing guarantees have a clear
owner and observation boundary. A preceding identity or file-state observation
MUST NOT substitute for a required later observation. Reusing resolved path
strings does not prove unchanged directory attributes, absence of reparse
points, file presence or identity. Do not introduce a whole-run mutable-state
cache, a second inventory, a Watcher or a convergence loop.

The initial Inventory remains the one zero-content processing list, not an
instantaneous filesystem snapshot. Existing exclusion policy, per-source
stability, root/path ownership, bounded diagnostics, global path/GUID validation,
persisted Manifest validation, publication and cleanup guarantees remain in
force. Unity-reported later changes remain on the existing queued update path.

The first implementation slice consolidates resource observation without
changing dispatch concurrency, stream/memory limits, YAML parser, database
transactions or timing meanings. Existing preparation spans measure its later
operational effect; no per-resource logs or new timing framework are required.

## 5.4 Ordinary YAML Provider and Fact lifecycle - 2026-10-16

This clarification consolidates bounded buffer ownership, optional diagnostics
and exact Fact-batch byte accounting along the existing ordinary YAML
Provider-to-Bridge-to-Aggregator path. It preserves the existing single source
stream, parser, reference semantics and canonical representations. It does not
introduce another Full Rebuild path or imply that the measured Provider core
interval is pure parser CPU time.

### Parse-owned buffers and necessary computation

One parse operation owns the lifetime of its bounded text buffers. Buffers may
be reused within the existing processing limits, but MUST NOT be shared by
concurrent parses without exclusive ownership. Success, failure and cancellation
must release that ownership; reuse MUST NOT expose stale content to another
parse. No whole-project buffer/content cache or retained resource body is
introduced. The implementation may choose a suitable bounded reuse mechanism;
this contract does not require a new pool or caching framework.

Production parsing MUST retain computation needed for syntax correctness,
reference extraction, Evidence, cancellation and existing resource limits.
Diagnostic-only summaries and fingerprints are opt-in. Disabling them MUST also
avoid their otherwise unnecessary event accounting, style aggregation and
summary construction. A count or state needed to enforce correctness or a
resource bound is not diagnostic-only and MUST NOT be removed under this rule.
The initial slice does not replace the parser or redesign the full event model.

### Immutable batches and exact byte evidence

Before an internal Fact batch is handed to another component, its owner MUST
freeze the collection and all fields affecting its canonical representation.
An `IReadOnlyList` view alone does not prove that its backing collection cannot
change. The exact byte count belongs to that frozen representation, canonical
codec and batch envelope; an estimate, average or pre-escape string length is
not sufficient evidence. Preserve existing Fact-count, serialized-byte and
single-Fact limits, including oversized-Fact rejection.

For one frozen in-process batch representation, exact serialized size is
computed once and reused at subsequent trusted internal handoffs. Consumers
MUST NOT serialize the same unchanged representation again solely to reproduce
that byte count. Building the evidence may use bounded per-Fact contributions
or a bounded canonical encoding, provided it remains exact and avoids
redundant full-batch materialization. This does not require retaining encoded
bytes when only their verified count is needed.

Provider and Aggregator batches have different canonical representations. The
Bridge conversion therefore creates a separately frozen Aggregator batch with
its own exact byte evidence; Provider byte counts MUST NOT stand in for
Aggregator byte counts. Reuse is confined to the representation whose owner
established it, not a blanket trusted/validated flag across formats.

### Responsibility at each handoff

- Provider owns normalized reference Facts, bounded batch formation, Provider
  canonical-byte evidence and terminal batch/Fact/byte accounting.
- Bridge owns Provider message/attempt continuity, conversion to Aggregator
  Facts, Aggregator batch freezing and its canonical-byte evidence, and
  reconciliation of both representations' terminal accounting.
- Aggregator Writer owns the active attempt, contiguous batch sequence, Fact
  source/path/provider binding, applicable count/byte limits, transactional
  insertion and persisted accounting. It consumes trusted frozen byte evidence
  without repeating its canonical serialization.
- Independent external, persisted or otherwise untrusted inputs retain their
  boundary validation. Evidence from a mutable collection, another codec or an
  unrelated attempt is not reusable. Existing callers without the internal
  ownership guarantee must not silently acquire trusted status.

All existing source/meta stability checks at their required observation times,
file-attempt isolation, rollback, initiating errors, cancellation, prior-active
generation protection, final graph/integrity validation and atomic publication
remain in force. This clarification does not change schemas, batching limits,
dispatch concurrency, queue/transaction policy, memory budgets, large-YAML
deferral, final database inspection or publication implementation.

### Implementation evidence and activation boundary

Generated verification must exercise the real production path and establish
unchanged canonical Facts/Evidence, batch accounting and failure outcomes.
Cover the changed boundaries: exact sizes including escaped/non-ASCII fields,
count/byte limits and oversized Facts, immutable handoff ownership, attempt and
sequence rejection, and buffer release on success/failure/cancellation. Retain
independent-input validation. Use bounded generated evidence to demonstrate
reduced repeated size computation and buffer allocation; no permanent
per-event instrumentation, per-resource logging or new timing framework is
required. Production and Harness graphs require their own build evidence and
an independent frozen read-only review.

Source/generated acceptance establishes behavior and eliminated work, not a
representative speedup, completed Full Rebuild or the `<=600s` product target.
Later representative measurement uses the existing timing and memory evidence,
with nested/parallel intervals and workload differences kept explicit. This
design approval alone does not authorize implementation, deployment, a Unity
operation or a real-project run; those remain under the corresponding task
grant. Historical Results and acceptance evidence remain unchanged.

## 5.5 YAML event handoff and deferred field paths - 2026-10-16

The next coherent Provider optimization reduces intermediate event work and
eager field-path construction within the existing single YAML parse. It keeps
the same YamlDotNet parser, source stream, Unity envelope validation and
reference semantics. TASK-104's partial Provider interval motivates inspection
but does not measure these operations individually or promise a speedup.

The parser owns YAML structure and Unity syntax validation, including contextual
duplicate-key rules, supported key/node forms, aliases/merge-key rejection and document
metadata. The reference consumer owns mapping recognition, relation extraction
and Evidence. These distinct responsibilities may retain separate traversal
state; eliminating one stack or skipping syntax validation is not the objective.

TASK-133's material collection semantics refine the earlier blanket duplicate-key
rule: known value-only Material properties skip reference analysis, and legacy
texture collections retain repeated ordered `data` entries. See the material
semantics in `external-source-parser-v1.md`. Structural reads, raw diagnostics,
reference identity checks and all publication requirements remain applicable.

The ordinary production handoff MUST avoid constructing a complete diagnostic
event object and diagnostic-only field conversions for every parser event when
the receiver does not need them. Use a lightweight event representation or
equivalent direct handoff within the same validation flow. An event's scalar
and position data must remain valid for their required lifetime. This does not
authorize a second parser, a bypass scanner or divergent ordinary/diagnostic
reference rules. Enabled diagnostic event/summary consumers retain their
existing values and failure behavior. Data needed for correctness, including
V4 document counts and coordinate transforms, is not optional diagnostics.

During traversal the consumer retains active path segments (mapping keys and
sequence indices) rather than an eagerly concatenated full path for every
container. Materialize a full string when existing Fact or Diagnostic output
requires it. Preserve the exact root/key/index format, JSON escaping of complex
keys, Unicode, empty keys, relation classification and Evidence line/column.
An emitted path MUST NOT change when the traversal advances or its storage is
reused. Keep traversal state local to the active parse and depth; no whole-tree
representation, process-wide cache or retained resource body is introduced.

A mapping recognized as non-reference MUST still have its descendants parsed
and considered for references. GUID-like ordinary text remains non-reference;
key order and recognized invalid references retain their existing outcomes.
The current null/local-reference diagnostics, counts and callback payloads
remain unchanged. Separating count-only from detailed diagnostics is deferred,
as is changing V4's per-document summary retention. This section changes no
Fact/schema/batch-byte contract, route, limit, concurrency or database policy.

Generated acceptance exercises the actual parser, reference consumer and
ordinary Worker wiring. Independent expected Facts/Evidence/Diagnostics cover
reference-sparse nested mappings/sequences, mixed reference/non-reference
subtrees, escaped/Unicode paths, document boundaries and existing malformed
input/cancellation behavior. Cover enabled diagnostics and V4-required counts/
coordinates through the nearest regression. Bounded test-only evidence must
demonstrate fewer intermediate event allocations and full-path constructions;
preserve that evidence even if an adjacent check later fails. Do not impose an
elapsed-time ratio or add permanent per-node counters/logging.

Production and Harness graphs and one focused source/generated chain precede
independent read-only review. Source acceptance proves equivalent behavior and
removed work; representative byte throughput, memory, complete publication and
the <=600s target require separately authorized operational evidence. No source
execution, release, deployment or real rebuild follows solely from this design
record. Earlier Results and accepted TASK-103/104 evidence remain immutable.

## 5.6 Preparation ownership and bounded Writer collection - 2026-10-16

Accepted design and source/generated implementation, tracked by TASK-107.
Attempt 4 passed 22/22 primary and 9/9 adjacent cases with independent
PASS / COMPLETE review and no actionable findings. Operational activation,
representative performance and complete-index acceptance remain pending.
Preparation and Writer work are implemented and reviewed together; their
measurements remain separate. This section does not reopen prior immutable
Results, activate producer batching, or authorize deployment/another rebuild.

### Preparation

Keep one zero-content initial Inventory and its downstream Manifest reuse.
There is no second scope enumeration to remove. The existing bounded meta
projection remains the downstream source of identity, digest and external-object
fields. Sorting, persisted Manifest validation and final graph validation remain.

For one Manifest `.meta` observation, give bounded content acquisition and
strong identity evidence one explicit owner. Reuse the observed handle/data
where their observation boundary permits, rather than keeping an identity-only
stream while opening an unrelated content stream and reacquiring identical
information. Read bytes and their identity evidence must describe the same
opened file. Retain required path-to-handle, before/after and initial Inventory
comparisons, presence/reparse observations, length/byte limits, cancellation
and existing failure precedence. Earlier mutable state is not proof of a later
state; this does not authorize a whole-run identity/attribute cache or removal
of the read-start checks accepted under TASK-101.

Ordinary non-conflicted `.meta` inputs should not require a complete extra text
decode, newline normalization and line-array materialization solely to decide
that conflict recognition is unnecessary. A bounded marker precheck or equivalent
single-owner approach may avoid that work. Preserve the exact recognized-conflict
policy, strict UTF-8/BOM and structured YAML validation, GUID/external-object
results, digest/identity evidence, and exclusion/error precedence. A marker
precheck is not a replacement parser or permission to accept malformed input.
Do not retain raw content beyond its observation or introduce a general reader
framework. These are work-reduction targets, not measured shares of preparation
time or a promised real-project speedup.

### Writer collection

Only an explicitly owned fresh Full Rebuild candidate selects the new collection
policy. Shared incremental and other Aggregator callers retain their existing
policy. Keep one implementation, one bounded queue and one Writer; no user-facing
alternative rebuild route, production producer-batching activation or nested
producer transaction buffer is introduced. Provider Fact batches and Writer
transaction batches have different responsibilities; preserve the former's
immutable representation, exact byte evidence and limits.

The Writer collects ordered messages before opening a database transaction.
Initially retain the existing maximum of 32 message operations and 4 MiB declared
work bytes, plus existing logical-message bounds. These units are not file/Facts
counts or a claim about actual heap usage. If the next message would exceed a
bound, finish the current batch and retain that message for the next batch.
Queue capacity, local collection, the pending message and executing batch must
have explicit bounded ownership without duplicating retained batch contents.

A temporarily empty queue is not a transaction boundary. The Writer may await
more input while holding its bounded collection, with no database transaction
open. This initial policy introduces no fill timer, adaptive threshold or new
user setting. Catalog-completion barriers flush preceding data before their
existing finalization; normal end-of-input flushes the remainder. Preserve
finalization's required database writes and transaction/error semantics. A
single file's completion/failure is an ordered message, not an automatic commit
boundary; file-attempt isolation, provisional cleanup and exact accounting remain.

Once a batch is ready, begin its transaction, process messages in order, observe
cancellation and commit. Cancellation/failure while collecting may discard
unwritten buffered input; while executing it must roll back the current transaction
and propagate the initiating outcome. Worker failure must release blocked
publishers through the existing queue completion path. No unfinished candidate
resume or per-batch crash-durable progress is promised. Section 5.1's fresh
candidate storage policy and durable atomic final publication remain unchanged.

Reuse existing aggregate batch counts, operation/byte distributions and bounded
ownership peaks in retained diagnostic evidence; preserve the distinction between
Writer batches and database lifecycle commit/autocommit counts. No per-file log
or new hot-path timing framework is required. Generated acceptance proves exact
results, bounds, barriers, cancellation/rollback, caller selection and removed
preparation work. Fewer commits alone are not performance acceptance. A separately
authorized combined deployment/run evaluates preparation, Writer, candidate wall
time, throughput, memory, publication and the unchanged complete-index <=600s goal.

## 6. Acceptance before activation

### Failure attribution (TASK-092, 2026-10-13)

Worker terminal results may carry the additive `failure_attribution` field,
whose explicit schema is `full_rebuild_failure_attribution_v1`. Existing result
schema, outcome, reason, publication proof, generation and acknowledgement
semantics remain authoritative. Historical results are not rewritten. Source
identity is the handoff's frozen binding identity and attempt identity is its
job ID; unavailable context is explicitly absent.

The initiating detail contains its stable terminal code, exception classification,
failure stage, fixed safe summary, and optional route/logical path. Classification
and stage are independent. Classifications are `io_failure`, `data_invalid`,
`resource_failure`, `route_failure`, `publication_failure`, `cancelled`, `timeout`
and `unclassified_failure`. Classification uses known exception types or explicitly
listed stable contract codes, never arbitrary message keywords, elapsed time or
last progress. Unknown types/codes and ambiguous aggregate causes stay unclassified.
Cancellation retains existing terminal behavior; an explicit stop-budget expiry
has timeout diagnostics and does not become user cancellation diagnostically.

Messages use trusted templates (under 128 characters), never arbitrary exception
Message, resource text or stacks. Codes/identities are bounded to 128 characters;
logical paths to 512, only safe project logical `Assets/` or `Packages/` paths;
route owners use the existing production owner set. Exception types use a bounded
allowlist with `unclassified_exception` for unknown types. Canonical result readers
validate these bounds and the source/attempt/terminal-code binding. Service failure
status/ack use the safe classification/stage summary and retain the original code;
lifecycle evidence binds the hash of the complete Worker result, including diagnostics.

Route context is attached to the exact exception at its actual failing call
boundary. Parallel exceptions never share a global last-path cursor; a composite
failure does not inherit one child's path. Missing route/path context is allowed.
Independent cleanup/diagnostic failures are retained in a bounded secondary list
(at most 8), preserving the initiating terminal reason. Unknown exceptions still
retain the gate's completed cleanup evidence when they propagate to the coordinator.
A failed diagnostic write cannot change the initiating terminal; fatal process
termination or allocation failure does not guarantee diagnostic persistence.

Before publication, failure/cancellation/timeout cannot create a success publication
proof or change the active generation. After the active-pointer switch, an exception
keeps the new active generation and uses the existing published-but-unclosed receipt
recovery path; diagnostics do not invent successful command completion. Focused
coordinator/codec/Service fixtures and independent build graphs are generated
evidence only, not a ZT rerun, Unity/Runtime activation or performance acceptance.

Acceptance status - 2026-10-09: TASK-065/066 source/generated boundaries and
TASK-067's declared Fixture Runtime/binding/reference-edit/move/deletion-recovery/
owned-cleanup scope are accepted,including TASK-074's ordered completion repair.
The TASK-067 D1 result explicitly does not claim a new creation callback from
retained assets,a runtime timestamp trace of acknowledgement ordering,or representative
performance. Earlier status-generation presentation discrepancy remains deferred.
TASK-075 prepares a separately authorized representative run; no legacy evidence is
rewritten and no installation/run is authorized by this status update.

The implementation and frozen verification must cover at least:

- absent `.meta` across ordinary YAML, identity-only, opaque, and large-YAML
  sources: no source read, record, Fact, edge, counter, or user warning;
- a directory without `.meta` whose descendant has valid `.meta`;
- a recognizable conflict: affected source excluded, bounded completion
  diagnostic emitted, and unaffected sources published;
- a bounded `.meta` projection overflow: excluded once with its reason/count/
  sample limit, without retry or raw content fallback, while unaffected sources
  publish; otherwise unhandled extensions remain opaque;
- malformed, ambiguous, unreadable, and unstable `.meta` cases that are not
  proven conflicts: fail closed with the prior generation unchanged;
- one Manifest `.meta` projection consumed by all downstream routes, with no
  second `.meta` parse for the same projection fields and no unbounded
  diagnostic output;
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

## Bounded ordinary-route scheduling clarification — 2026-10-17

TASK-112 changes only initial-candidate scheduling under
`full_rebuild_coverage_v2`. Complete Inventory capture and validated persisted
Manifest remain a barrier before route work. The scheduler streams records and
runs at most two ordinary YAML resources on bounded concurrent workers when both
`ParserConcurrency >= 2` and `MaximumOpenAttempts >= 4`; otherwise it uses one.
The same derived width governs v2 content-stream capacity at Coordinator/factory
creation and profile validation. Default/non-v2 Governor capacity remains one.

Every non-ordinary record drains ordinary workers before retaining its existing
identity/deferred/V4 behavior. Ordinary and V4 reservations remain mutually
exclusive. Reader, preparation and Bridge state are route-owned; the orchestration
owner alone updates the route map, indexed count and aggregate progress. One
SQLite Writer and existing queue, transaction and memory policies remain intact.

Each active resource can have a YAML Attempt and a meta Attempt open together.
Every resource enqueues its terminal messages before its worker returns. A new
resource occupies only a released scheduling slot, and the single FIFO Writer
therefore consumes that slot's prior terminals before its successor's starts.
At width two this bounds open ordinary Attempts by four, including queued
terminals; resource slots are not individual Attempt slots.

Fatal failure/cancellation stops admission, cancels siblings, and joins every
started worker before Writer/catalog completion, candidate validation, publication
or shared-resource disposal. The initiating failure remains authoritative. Failed
candidates preserve the prior active generation and queued Unity imports.
Post-publication incremental work remains serial.

Generated route-overlap/equivalence tests and independent static review establish
only the declared source/generated boundary. Representative throughput, complete
Full Rebuild duration, the `<=600s` goal, delivery and Unity acceptance remain
separate pending gates. Historical Results and partial operational timings are
not rewritten by this clarification.
Repair clarification — 2026-10-17: scheduling prediction and route execution share
one deferred eligibility decision: with DeferLargeYaml enabled, .unity/.prefab
sources at or above the fixed 256 MiB threshold defer regardless of V4 mode or
configured activation threshold; identity-only classification retains precedence.
Deferral-disabled V4 selection keeps its existing settings policy. Concurrent
ParsingProvider observations retain each route's logical-path interval; existing
union timing merges overlaps without double-counting and preserves incomplete
intervals at terminal capture. These repairs do not change scheduler width,
Governor/Writer/Reader policy, timing schema or operational acceptance.

## Identity-only overlap clarification — 2026-10-19

The 2026-10-17 boundary rule is narrowed for the next scheduling slice under
`full_rebuild_coverage_v2`: an `identity-only` route is now a separate single-slot
lane and may overlap the bounded ordinary lane. Identity-only routes remain
serialized with each other. Deferred and V4 routes retain the hard boundary and
drain both active lanes before execution; ordinary and V4 reservations remain
mutually exclusive in the Governor.

The production scheduler uses an explicit lane classifier so route ownership is
not inferred from the old non-ordinary boundary path. Cancellation, route or
Writer failure still cancels and joins both lanes before catalog completion,
publication or disposal, while the single FIFO Writer and per-resource message
order remain unchanged. The focused contract suite covers overlap, failure join,
equivalence, capacity, attempt bounds and retained deferred/V4 exclusion.

This is a functional scheduling change only. It does not claim representative
throughput, wall-time speedup, complete Full Rebuild duration or release/Unity
acceptance; those remain separate gates.


### 2026-10-22 TASK-146 bounded Manifest preparation

Only the v2 initial candidate selects bounded preparation after frozen Inventory.
Width follows existing parser/open-attempt limits (two if >=2/>=4, else one).
Running plus completed-unaccepted preparations never exceed width. Each resource
retains pre/read-start/post identity checks and owns/disposes its readers. Only
bounded records/read statistics/exclusion results escape; no source/meta bodies.
The live ownership bound is width times the existing per-resource scanner limits:
at most two 4MiB Meta byte buffers (plus the existing bounded decoding/projection
and source-prefix allocations), two bounded Manifest records, four nullable read
statistics and two exclusions/errors. Each worker retains at most its existing
reader/identity lease plus a transient identity-query handle; width two therefore
requires at least four existing open-attempt slots. Returned results hold no live
stream/lease, and no task or result is retained beyond the two owned entries.
The coordinator commits legacy observational callbacks and policy exclusions in
input order. A known worker failure and new admission synchronize on one gate.
Earlier inputs determine failure precedence; later errors do not cancel them.
External cancellation may stop all work. Early iterator disposal and consumer
failure cancel/join all workers before shared cleanup; failed candidates cannot
publish. Recognized conflict/overflow exclusions and full persisted/readback
Manifest barrier, canonical sorting and uniqueness checks remain unchanged.

Opt-in PreparationConcurrency identifies this mode, attempted/finished/failed
work, accepted and unaccepted progress, owned/running peaks and ordered wait.
Collection groups/details are cumulative attempted worker work, never additive
wall shares. CollectionCost residual is null in this mode; scheduler lifetime
includes downstream sorter pauses, while ManifestPreparation v1 retains its
literal iterator-consumption/sort-complement/readback partition and total wall
time. Historical receipts without PreparationConcurrency retain serial semantics.
No representative benefit or <=600s result is established by generated fixtures.
