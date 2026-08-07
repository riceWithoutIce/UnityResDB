# Unity YAML Document-Range v4 User Settings

Status: `DECIDED / PREVIEW SETTINGS AND GENERATED WORKER ROUTE IMPLEMENTED / PREVIEW DEFAULTS FROZEN / PRODUCTION ACTIVATION NOT AUTHORIZED`

Contract identity:
`unity-yaml-document-range-v4-user-settings/v1`

Preview implementation identity:
`unity-yaml-document-range-v4-user-settings-schema/v1`

The preview schema is a project-local control-plane document at
`Library/ResDB/control/external-v1/parallel-settings.json`. It is generated
state and is not tracked project configuration. The existing coverage settings
document under `ProjectSettings` remains unchanged.

## 1. Purpose

This contract defines the current-version user-facing settings boundary for
Unity YAML document-range v4. It exposes a small project-scoped control surface
without turning worker count, Parser count, structural capacity, or internal
resource formulas into tuning options.

The four-range/worker/Parser result remains the current development and
acceptance comparison baseline. It is not a fixed concurrency setting or a
promise that every eligible source produces four final ranges. Five-or-more
lanes may result from an explicit advanced target-range override, but their
automatic tuning, recommended values, and performance claims remain deferred
to a later versioned iteration.

## 2. User-facing surface

The current version exposes these concepts:

| Surface | Visibility | Decision |
| --- | --- | --- |
| Large-file processing mode | Standard | Expose `off`, `automatic`, and `manual_only`. |
| Provider activation threshold | Standard | Expose the supported Provider's absolute file-size threshold in MiB. |
| Target range size | Advanced, collapsed by default | Expose `target_range_bytes` as an absolute MiB value. |
| Complete-file deadline | Advanced, collapsed by default | Expose a finite reviewed value below the engine ceiling. |

The UI presentation name is `Target range size`, not `Per Parser size`.
`target_range_bytes` is a planning target. Complete Unity YAML document
boundaries, the small-tail rule, and the maximum merged-range rule determine
the final intervals and may make their byte lengths unequal.

The mode is a control-plane presentation setting rather than a raw v4 profile
field:

- `off` prevents automatic document-range admission. It does not modify the
  reviewed base profile.
- `automatic` permits the existing Provider capability and profile admission
  checks.
- `manual_only` disables automatic admission while retaining only the separate
  explicit manual-large-source contract.

Only a Provider already enabled by a reviewed capability may appear as an
editable setting. A user may disable supported behavior but cannot enable a
reserved, unsupported, or unknown Provider.

## 3. Target-range consequence

The planning estimate is:

```text
estimated_range_count = ceil(source_length_bytes / target_range_bytes)
```

The estimate is observational. Final range count comes only from the immutable
source length, the complete-document plan, and the active effective profile:

```text
final_range_count = worker_count = Parser_count
```

An advanced override may therefore produce fewer or more than four Parsers.
Any valid final count at or below the immutable structural limit remains a
correctness- and safety-supported engine path. The current version makes no
performance promise for a user-selected value and does not label five-or-more
lanes as a recommended optimization.

## 4. Validation envelope

The UI cannot accept arbitrary positive bytes and defer failure until parsing.
It derives the legal `target_range_bytes` interval from the immutable reviewed
base profile and validates the complete candidate before applying it.

At minimum, the existing cross-field rules remain true:

```text
boundary_search_before_bytes < target_range_bytes
boundary_search_after_bytes  < target_range_bytes
small_tail_bytes             <= target_range_bytes
target_range_bytes           <= maximum_merged_range_bytes
maximum_merged_range_bytes   <= target_range_bytes + small_tail_bytes
```

The UI expresses bytes as exact whole MiB values. The preview implementation
uses the following bounded envelope; these values are development defaults and
do not authorize production activation:

| Setting | Preview default | Accepted interval |
| --- | ---: | ---: |
| Provider activation threshold | `256 MiB` | `256..2047 MiB` |
| Target range size | `128 MiB` | `64..2047 MiB` |
| Complete-file deadline | `300000 ms` | `1000..599999 ms` |

The deadline is finite and remains strictly below the engine-owned maximum of
`600000 ms`. Zero, unlimited, above-ceiling, and raw command-line deadline
values are invalid. The envelope may be revised only by a versioned profile
decision; the UI must not invent or clamp values outside it.

## 5. Non-user settings

The following remain internal reviewed profile values:

- boundary search before/after bytes;
- small-tail and maximum merged-range bytes;
- process Working Set and session spill ceilings;
- worker batch target bytes and item limit; and
- per-lane, coordinator, integrity, and reduction reservations.

The following are never user settings:

- `worker_count` or `parser_count`;
- the immutable 32-lane structural limit;
- profile schema, contract identity, profile ID, profile version, configuration
  hash, or profile epoch; and
- source-specific range boundaries or plan identity.

## 6. Candidate and apply semantics

The user edits a bounded project setting, not raw profile JSON. Applying a
change must:

1. compose one complete candidate from the immutable reviewed base profile and
   the requested user values;
2. validate strict schema, cross-field arithmetic, Provider capability, deadline,
   resource, and structural limits without changing the active profile;
3. derive canonical JSON and a new effective configuration hash;
4. atomically promote the candidate only after every check passes; and
5. preserve the previous active profile and epoch on any failure.

The system owns profile identity and version advancement. A semantic no-op does
not advance the epoch. A running attempt remains pinned to the profile hash and
epoch with which it started. A successful settings change applies only to a
later explicitly or normally scheduled attempt; it does not cancel, retry, or
restart current work.

An invalid change returns `parallel_profile_invalid`. The UI retains the
requested draft separately from the active effective values and presents the
failure without silently repairing, clamping, widening another field, or
falling back to the ordinary Parser.

## 7. Capacity and failure behavior

After a valid profile is active, planning and admission preserve existing v4
terminal behavior:

- no legal complete-document plan returns `parallel_range_plan_failed`;
- final range count above 32 returns `parallel_capacity_exceeded`;
- insufficient bounded resources return `parallel_resource_admission_failed`;
- the effective deadline returns `file_timeout`; and
- source/meta drift, cancellation, reduction, rollback, and cleanup failures
  retain their existing distinct codes.

The engine does not reduce final range count to four, clamp it to 32, enlarge
`target_range_bytes`, start worker waves, reuse Parsers, or select a serial
fallback to make an override succeed.

The connected Worker records every structured Unity YAML routing decision in a
fixed-shape result-v2 summary. Ordinary decisions do not create per-file
receipt files. Once a source is admitted, success requires complete
integrity/reduction followed by exactly one atomic Provider attempt; any
planning, execution, cancellation, cleanup, receipt, or Aggregator failure
fails the Worker job with zero v4 Facts and no ordinary Parser fallback.

Each admitted source has one detailed receipt capped at 256 KiB. It exposes the
pinned settings hash/epoch/effective-profile hash, source/meta/pair identity,
admission, final lane count, execution ownership and rollback, Aggregator
terminal, and stable failure code without including source content.

## 8. UI and observability

The Unity Window keeps standard controls visible and the Advanced section
collapsed by default. Target range and deadline use numeric controls with
explicit units. Reset restores the reviewed recommended value; Apply is an
explicit command and remains disabled while the draft is invalid.

The control and status surfaces expose, without source content:

- reviewed default and active effective values;
- configuration source: `reviewed_default` or `project_override`;
- draft validity and the last apply receipt;
- effective profile hash and epoch;
- planning estimate and final range/worker/Parser count for each attempt; and
- terminal error code, cleanup state, and whether the active profile was
  preserved.

An advanced value that produces five-or-more lanes is visible as a project
override. It is not converted into a warning-based failure or a performance
claim.

## 9. Persistence boundary

The preview desired/effective document uses
`unity-yaml-document-range-v4-user-settings-schema/v1` and is stored at
`Library/ResDB/control/external-v1/parallel-settings.json`. Its canonical root
contains exactly:

- `settings_schema`, `project_id`, `source`, and `mode`;
- `parallel_activation_threshold_bytes`, `target_range_bytes`, and
  `deadline_milliseconds`;
- `configuration_hash` and `profile_epoch`; and
- `last_apply`, containing the decision, acceptance, changed flag, candidate
  hash, epoch before/after, timestamp, and bounded error code/message.

The candidate is composed in memory and the complete effective document is
atomically promoted as one file. This decision preserves all of these
boundaries:

- settings are project-scoped and never stored in user-global preferences;
- the user does not edit generated candidate, active-profile, hash, or epoch
  files directly;
- generated candidate, active, receipt, and runtime state remain under the
  selected project's `Library/ResDB`;
- no setting contains an absolute machine path, source identity, or secret; and
- changing execution settings does not silently change resource coverage or
  reuse a coverage-only settings hash as the effective profile hash.

The historical tracked coverage settings schema and accepted Unity Window v1
contract remain unchanged. This preview document controls only the future
document-range route and does not change coverage or invoke a build.

## 10. Required implementation validation

The schema, settings model, Unity Window, request handoff, and generated Worker
route coverage prove:

- default values compose byte-for-byte with the reviewed base profile;
- a target-range override changes only the intended effective field and hash;
- invalid target/deadline values start zero Parsers and preserve active state;
- boundary/tail/merge cross-field limits are enforced before Apply;
- no-op, valid update, invalid update, and same-version drift are deterministic;
- running attempts remain pinned while later attempts observe the promoted
  profile;
- exact-at-32 and above-32 plans retain existing capacity results;
- reset restores the reviewed value without modifying internal resource fields;
- unsupported Provider enablement remains impossible; and
- reports distinguish default and advanced-override execution.

The generated Worker route additionally proves that disabled/ineligible inputs
retain the ordinary route, admitted success emits one atomic attempt, admitted
planning and execution failures do not fall back, and a 2,000-decision ordinary
set retains fixed-size order-independent summary behavior.

Generated contract tests must pass before Unity EditMode validation. Neither
stage authorizes a representative source read, production profile activation,
Prefab expansion, or Package release.

## 11. Current validation status

The codec, bounded validator, atomic store, generated/EditMode coverage, Unity
Window controls, request-v2 handoff, automatic admission, planning,
integrity/reduction, atomic Provider attempt, bounded receipt summary, and
external Worker generation publication are complete. Missing settings use the
non-writing reviewed default; schema drift, foreign project identity, canonical
drift, and admitted execution failure fail closed.

The full generated contract suite passes 78/78. Its end-to-end publication case
uses one bounded 256 MiB source with two complete documents and verifies exactly
two ranges, two workers, two concurrent Parser lanes, one reduced Provider
attempt, one immutable `valid_complete` generation, SQLite integrity, balanced
resource ownership, zero fallback, and immediate generated-source cleanup.

Repository-fixture and representative-project acceptance remain separate next
steps. Representative large-source execution remains separately notified and
authorized.
