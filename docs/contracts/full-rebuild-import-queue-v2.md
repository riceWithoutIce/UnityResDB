# Full Rebuild import observation queue v2

Status: source contract for the inactive `full_rebuild_coverage_v2` route. This
wire is separate from legacy change-queue batches and their sticky bulk-dirty
fence. The production incremental sink and readers are wired in source, but
this contract does not activate v2 Runtime or a real-project service.
The 2026-10-06 development-reset policy below is frozen documentation;
its TASK-069 implementation/acceptance is still pending.

The Editor owns `Library/ResDB/control/import-queue-v2`. An observation is a
canonical UTF-8 JSON document with one trailing LF at
`observations/<20-digit-sequence>.json`. Its required members, in order, are
`schema`, `project_id`, `instance_id`, `config_hash`, `sequence`, `imported`,
`deleted`, and `moved`. `schema` is `resdb-import-observation-v2`; `moved`
contains ordered `from_path`/`to_path` pairs. Paths are normalized,
project-relative callback hints, never source content or validated Facts.
Unity may report an asset callback following a `.meta` change; a separate
`.meta` callback is not required. A move crossing the configured scope is
represented as an import or deletion on its owned side.
The callback writer and production reader use the formal binding's exact
exclusion rules. `**/<directory-name>/**` matches a complete directory segment
at any depth below a configured root, including the directory subtree itself;
substring names and ordinary filenames do not match. Excluded-only callbacks do
not publish an observation, and excluded paths cannot enter a persisted body-read
or incremental-reconcile route.

The producer serializes appenders with `queue.lock`, publishes the observation
durably, then atomically advances `head.json`. The head has `schema`,
`project_id`, `instance_id`, `config_hash`, and `high_watermark`, with schema
`resdb-import-queue-head-v2`. A missing head with observations, gaps, malformed
or orphan observations, invalid ownership, and an uncommitted observation beyond
the head are errors; they are not silently reconstructed or discarded.
Observation and head paths stay under the selected project's generated root;
reparse traversal is rejected. One observation is bounded to 4096 path entries
and 256 KiB, with a maximum sequence of 100,000. Exceeding these bounds fails
closed; no automatic source-tree rescan is permitted.

## Development-stage explicit reset boundary

The [binding contract](project-binding-and-admission-v2.md) and
[workflow](../workflows/lightweight-development-workflow-v1.md) permit a
declared explicit reset of an incompatible, unreleased development queue.
No old-queue compatibility, lossless migration or per-binding parallel queue
layout is required; the single fixed active root above remains authoritative.
This does not change observation/head/fence/outcome schemas or hash meanings.

Normal producer/reader operations still reject corrupt, orphaned or mismatched
state. Initialize with a matching binding, startup/reopen, queries, Retry and
capture enablement changes do not clear it. Only a named incompatible
transition/reset, under verified project-local ownership and quiescence of
writers/readers/Worker/control work, may discard the declared old state.
Unsafe/reparse paths, unknown ownership and active use refuse without killing
processes. Policy approval is not real-project cleanup authority.

Reset must cover head/observations, queue-owned acknowledgements/fences and
effective application watermarks/recovery state; an old head or applied
watermark must not be paired with new observations. Historical job/generation/
validation receipts remain unchanged and must not count as new application.
Production reusable intents/outcomes are the sequence-keyed application state
at `Library/ResDB/service/external-v1/runtime/incremental-v2`; reset its effective
progress together with the queue, never unrelated runtime or generation evidence.
Success requires a current-binding usable queue with no old effective progress.
Partial reset/commit failure exposes the initiating error and cannot report
successful adoption or freshness. After destructive reset begins, old queue
loss is allowed; no lossless rollback or multi-file atomic-deletion promise.

Discarded pending observations or broken application continuity require an
explicit new baseline/rebuild, not a false `caught_up` claim from an empty
queue. Preserve user resources, settings/logical identity, Runtime and published
databases/evidence; no automatic Full Rebuild. The permitted reset is an explicit
operation boundary, not weakened canonical/digest/publication validation.

## Normal fence and application protocol

Before the one-time v2 Inventory, Service writes a per-job
`resdb-import-queue-fence-v2` document under `fences/<job-id>.json`. The v3
Worker handoff binds its SHA-256; the v3 receipt repeats that digest and binds
the initial Inventory identity. Worker revalidates the fence and the complete
queue prefix before publication. Newer observations remain pending and do not
mutate the frozen candidate. There is no v1 final Inventory or convergence
proof in this route.

After a successful baseline publication, a single incremental sink accepts
pending observations in sequence. Outcome dispatch is strict and keyed by the
document's exact `schema` member. The accepted TASK-066 transport fixture may
emit `resdb-import-incremental-outcome-v2`, whose exact members are `schema`,
`sequence`, `observation_sha256`, `generation`, and `outcome`. It represents an
accepted observation that did not publish a new generation: `generation` must
still be active and `outcome` must be `accepted`.

The production Fact-replacement sink emits
`resdb-import-incremental-outcome-v3`. Its exact members are `schema`,
`sequence`, `observation_sha256`, `parent_generation`,
`successor_generation`, and `outcome`. Parent and successor must be distinct
canonical generation identities. The observation and digest must match the
queued entry, `outcome` must be `accepted`, and the successor must be the
active v2 generation before acknowledgement. Unknown schemas, v2 members in a
v3 document, v3 members in a v2 document, or a policy/generation mismatch fail
closed.

Each production acceptance has a durable intent binding the observation to one
parent and one successor. A normal serial drain advances the expected parent to
the preceding successor. If the successor became active and the process stopped
before writing or copying its acknowledgement, restart recovers the same intent
and outcome without republishing. An active generation that is neither the
intent parent nor its successor is unrelated drift and cannot be adopted into
the chain. Publication alone never acknowledges. Only a durable matching
outcome permits the canonical bytes to be copied under
`acknowledgements/<20-digit-sequence>.json`.

Restart re-reads observations and acknowledgements. Failure, cancellation,
unavailable sink, corrupt evidence, or unrelated active-generation drift leaves
the observation pending. Queue state is reported separately from generation
coverage as `caught_up`, `pending`, or `unavailable`, with nullable
`unity_observed_watermark` and `unity_applied_watermark`. `caught_up` requires
equal present watermarks; `pending` requires an applied watermark strictly below
the observed watermark; `unavailable` carries either both last-known
watermarks or neither. Query schema 3 and Project Control status v2 expose these
fields. `require_fresh` succeeds only for `caught_up`; it does not reinterpret a
published baseline as including pending Unity observations. These states prove
durable handling only through the reported Unity callback watermark, not every
external filesystem change.

Source-only interoperability validation conditionally compiles the exact
production Editor writer together with its production JSON and atomic-file
dependencies into the Project Service validation harness. Generated callback
arrays execute that writer, and the production Service reader and production
incremental sink consume the published files; no fixture-local queue producer
may substitute for this boundary. The frozen validation snapshot also binds the
static `AssetPostprocessor -> UnityResDBAssetChangeIngress ->
UnityResDBImportQueueV2` call chain plus the Editor query/Project Control and
Sidecar schema-3 readers. This evidence proves normalization, canonical durable
publication, restart retention, affected-path Fact replacement, successor
recovery, and source-level reader compatibility over owned generated roots. It
does not prove live Unity callback timing, AssetDatabase behavior, Runtime
activation, or real-project performance.
