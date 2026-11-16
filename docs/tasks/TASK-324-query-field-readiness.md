# TASK-324: Query field readiness

## Status

BOUNDED_GOODS_MILESTONE_PASS — scope/profile/Full and independent ten-query stage completed;
saved-evidence narrow review PASS. Earlier STOPs remain immutable.

Current evidence: [completed scope/Full slice](../../.codex-artifacts/task324-field-attempt-03/conclusion.md)
and [independent query stage](../../.codex-artifacts/task324-query-stage-01/conclusion.md).
These are separate authorized stages, not one resumed or uninterrupted attempt.

Historical attempt 01: the user subsequently authorized one field attempt. Attempt 01
stopped at route admission because the existing Unity MCP listed only another project;
ZT was absent. Scope/profile/Full/query and target writes all remain zero. That attempt
is closed. See [field conclusion](../../.codex-artifacts/task324-field-attempt-01/conclusion.md).
The earlier outstanding-authority and unstarted statements describe local preparation.

- Parent task / authorized stage: TASK-323 follow-up and E3 bounded Material / Animation validation.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at dispatch
- Selection reason: bounded plan/compiler repair with focused offline controls and stable-result review.

## Objective

Replace the unusable cross-scope query sequence with an explicit post-publication
query contract. Prepare and check a pure plan/compiler, response validator and thin stdio adapter;
do not confuse this local result with a working live transport or field acceptance.

## Scope

- Primary files: this card and local evidence in
  [task324-query-field-readiness](../../.codex-artifacts/task324-query-field-readiness/).
- Exact target, candidate pins, selected source manifest and baseline are recorded in
  `plan-inputs.json` there, referencing existing TASK-309/TASK-319/TASK-323 evidence.
- Reuse the installed candidate. The proposed next field effects are one reviewed scope
  replacement, one explicit Formal Base activation, one manual Full with configured
  stop budget 120 seconds, then one connection with ten read-only calls.
- Preserve user resources/meta, old generations, backups, unrelated project state and
  all STOP evidence. No install, restart, Recovery, resource edits or full-Assets scan.
- Planner owns retained local preparation evidence until the bounded field decision
  and subsequent evidence-retention review. Pure helpers own no process, lock or listener.

## Authorization envelope

- Source: the user's current “ok 继续” after the proposal to repair the next card and
  prepare execution tooling. Necessary local implementation, debugging and narrow review
  are covered without further approval.
- TASK-323's separately authorized single attempts are closed. Its final repair grant
  covered package-pointer completion and read-only reopen admission; this task does not
  revive those attempts or infer a further scope/Full/query attempt from them.
- Genuinely missing field authority: the new independent scope/profile/Full/query effects
  listed above, with their actual connection and call budget. Ask only for that addition
  after preparation makes it concrete. A new card or local correction adds no approval gate.
- No Unity, target filesystem/process read, MCP connection or target write is performed
  by this local slice. A future live operator must also have an identified existing Unity
  MCP route and product bridge entry; route availability is separate from authority.
  The adapter's offline fake-child pass does not prove the real endpoint is available.

## Constraints

- Historical user limits remain binding: stopped TASK-323 attempts stay stopped; no retry
  or reconnect is performed by this task. A future authorized attempt gets independent
  evidence and its own frozen budget; this card grants no extra attempts.
- Product bridge reads a fixed project/config identity at startup. Therefore the old
  baseline is file evidence, not call 1 on a connection spanning scope replacement.
  Only start the sole query connection after successful new-scope publication.
- Freeze the expected new config and generation from the actual successful Full receipt;
  do not compare them for equality with the old-scope baseline. Every successful read
  in the ten-call sequence must instead match that new binding.
- All calls use `require_fresh=false` where supported. Preserve the returned freshness
  proof and its identity; freshness is reported, never required for this field goal.
- Coder is the only writer. Verifier reviews the stable local result read-only. No broad
  test suite, general transport framework, install wrapper or production change.

## Product control and protection sequence

After applicable field authority and fresh read-only target admission, use the existing
Unity MCP only against the exact identified target. Normal Project Control UI or reflection
into the same product API is permitted; no direct request/control JSON editing.

1. Setup → Advanced / Diagnostics → Change Resource Scope: preview the reviewed replacement,
   preserve its exact source/target records, then confirm Apply once. The product uses
   `UnityResDBProjectServiceSupervisor.BeginScopeReplacement(preview)` and owns graceful
   stop, replacement and readiness. Observe its terminal outcome before proceeding.
2. Explicitly activate Formal Base through the normal Build Profile action, backed by
   `UnityResDBExternalControlStore.EnqueueProductionExecutionProfileActivation`.
3. Index → configured stop budget 120 → First Full Index / Full Rebuild once, backed by
   `Enqueue(UnityResDBExternalCommandKind.FastFullRebuild, 120000)` through the admitted
   product action. No Recovery, automatic second Full or service retry.
4. Verify publication and capture a new binding receipt before opening the stdio bridge.

The product contract is [scope-replacement lifecycle](../../Packages/com.rice.unity-resdb/Documentation~/scope-replacement-lifecycle.md).
After scope commit, current status may be `scope_baseline_required` with no current
generation/coverage. The old Base is a retained predecessor under its old config, not a
current-query baseline; do not require it to remain readable through the new binding.
Before/after protection compares the existing old-generation files, package/lock/runtime
and selected source/meta bytes against their frozen records. Settings/profile/current
pointer may change only as the approved replacement/activation/publication requires.
Keep all historical backups/evidence under their recorded ownership; no broad deletion,
rollback, second backup/install or complete project rehash is part of this sequence.

## Proposed fixed post-Full query sequence

All page calls start with `cursor=null` unless explicitly stated. Search uses the reviewed
root as a literal substring, `limit=32`; graph calls use `limit=200`.

1. `resdb_status`: new config/generation available, published, full expected coverage.
2. `res_search_base`: all supported types; exactly 32 identities, `has_more=true`.
3. `res_search_base`: unchanged arguments and exact returned cursor; remaining nine,
   `has_more=false`, null next cursor. The union must exactly match all 41 frozen
   path/GUID/type/source-hash records, in BINARY order, with no duplicate or omission.
4. `res_get_base`: first Material in the combined sorted results; complete identity/facts.
5. `res_get_base`: first Animation in those results; complete identity/facts.
6. `res_base_dependencies`: the selected Material's **source** GUID, not its target GUID.
   Require one complete bounded page equal to that resource's stored facts. If more than
   200 facts would be needed, stop as insufficient evidence for this fixed plan.
7. `res_base_references`: the selected Material's first returned fact's **target** GUID;
   the target need not belong to Base. Validate all returned source identities and target
   GUIDs and witness the selected fact verbatim. If the witness is outside the first page,
   stop as insufficient evidence; do not make an extra call or infer no incoming reference.
   A paged result is only first-page evidence, not a complete incoming graph.
8. `res_search_base`: same root, exact `resource_type="Animation"`, `limit=32`; exactly the
   eight frozen Animation identities, no continuation.
9. `res_search_base`: all-supported arguments with `cursor="a"`; expect precisely
   `invalid_cursor` / `The query cursor is invalid.`. The legal character passes MCP
   argument validation but cannot decode as a cursor. Do not use `%%%`, which instead
   fails argument validation. This expected rejection is a successful test, not STOP.
10. `resdb_status`: same new binding, generation and coverage as call 1.

The validator consumes the actual MCP `CallToolResult`: successful content is the observed
object `{schema,data,freshness}`, with the SDK's `structuredContent.result` wrapper accepted
and cross-checked against text content. It does not require the UI-only IPC envelope's
`ok` or `request_id`. The expected rejection must be the exact MCP error text
`An error occurred invoking 'res_search_base': invalid_cursor: The query cursor is invalid.`
The adapter preserves raw stdout, every JSON-RPC message and each complete tool result;
it does not manufacture an IPC response from an MCP exception. Any unexpected error stops.

`stdio_driver.py` reuses the established newline-JSON-RPC transport pattern: one child,
initialize, exact five-tool catalog/schema check, fixed ten calls, at most 30 seconds per
exchange and 120 aggregate tool seconds. It opens the pinned installed executable with
`mcp-bridge --project-root` only after receipt/selection checks and an explicit live CLI
authorization flag. There is no default live launch, retry or reconnect. On exit it closes
stdin and allows ten seconds for EOF shutdown; failure records STOP and closes only its
original owned child handle. This is direct stdio protocol evidence, not registered-AI evidence.

## Non-goals

Live readiness/acceptance in this local slice, source parsing changes, installation, scope execution, Full,
freshness qualification, recursive graphs, Enrichment, performance or full-project support.

## Acceptance Criteria

- [x] The local compiler produces exactly the declared adaptive calls and preserves the
  returned cursor. Dependencies/references use the correct source/target roles.
- [x] The validator rejects mixed config/generation, missing/duplicate/misordered pages,
  wrong source hashes and wrong graph direction, and latches STOP after a real anomaly.
- [x] Empty selected Material facts stop before graph queries; no target is invented.
- [x] Expected cursor rejection is checked exactly; unexpected errors and malformed
  envelopes stop without retry. All complete responses remain caller-owned evidence.
- [ ] Generated offline controls pass and a stable Result is independently reviewed.
- [x] Local pass explicitly leaves real transport/authority/admission unestablished.

## Gate Classification

- Functional hard gates: an incorrect accepted response, wrong request compilation,
  wrong identity/coverage result, or continuation after a validator STOP.
- External prerequisites: only a future live operation needs actual route availability,
  binding, target admission and applicable new field authority. They do not block local work.
- Evidence warning: generated controls prove the helper, not Unity, the product bridge,
  a new Full, scale, freshness or target preservation.
- Functional verdict: local Coder PASS, independent review pending.
- Evidence status: generated controls COMPLETE; actual field DEFERRED.

## Verification

- Exact command: `python -B .codex-artifacts/task324-query-field-readiness/controls.py`.
- Controls use generated MCP payloads and fake stdio children only; no real target,
  network, installed bridge or actual MCP access. Five subprocess cases cover normal ten
  calls, first-anomaly stop, timeout, early EOF and a fake child ignoring stdin EOF.
- Adjacent regression: none; production query contracts are unchanged.
- Local failures/corrections are preserved and handled autonomously within scope.

## Result

Coder local PASS. `query_plan.py`, `stdio_driver.py`, `controls.py` and `plan-inputs.json`
are retained with generated-control transcripts/results. Exact latest output is linked
from local `RESULT.md`; 28 controls passed, including the five fake subprocess paths.
The earlier successful generated snapshot is retained; the subsequent correction to use
the SDK's actual structured `result` wrapper is disclosed rather than treating a pure
payload variant as proof of real MCP transport. No production source was changed and no
real target/process/MCP was accessed. The adapter checks the future selected-manifest and
runtime executable pins before a live launch; that future receipt does not exist yet.

Actual execution used native model/reasoning inheritance; the tool does not expose a
reliable resolved model/reasoning value, so none is asserted. Stable-result independent
Verifier review is pending. Local artifacts remain Planner-owned evidence; fake child
handles were closed, including bounded forced closure of the two deliberately unresponsive
fake children, with their primary/closure outcomes retained separately.

## Next

- Actor: Planner.
- Action: this bounded milestone is complete. No additional live query, scope/profile/Full,
  installation or audit is needed. Reassess future capacity or maintenance work separately.

### Independent review closure

Local preparation PASS; generated evidence COMPLETE. The original graph-order finding
was corrected to source GUID/ordinal order and its focused read-only recheck passed.
Final 28-control hashes and neighboring fake-child outcomes match. Full review and
recheck are retained in [review.md](../../.codex-artifacts/task324-query-field-readiness/review.md).
Earlier pending-review statements record the Coder handoff point. Actual field effects
remain unstarted; no new live authority is implied by this local verdict.

### Authorized field attempt 01 — route-admission STOP

The user authorized the proposed single field attempt. The existing Unity MCP resource
listed a different project and did not identify the intended target. The operation stopped
before target admission, Editor tool calls, scope/profile/Full or query. No automatic
reconnect, alternative endpoint probe or foreign-project action occurred. This is
BLOCKED_EXTERNAL_PREREQUISITE / PARTIAL evidence, not a product failure. Immutable STOP
and ownership records are retained in the linked field conclusion above. Next actor:
User makes the intended project's existing Unity MCP normally available; Planner must
use applicable authority and independent evidence for any later attempt, not resume 01.

### Authorized independent attempt 02 — local admission-tool STOP

After the user authorized the same scope as a new independent attempt, exact project
and Editor readiness resources identified the intended target. Read-only admission then
stopped at a helper's historical whole-manifest hash check, before any Editor mutation or
target write. Semantic diagnosis found only the user-added Unity MCP package dependency;
the ResDB package entry is unchanged. Scope/profile/Full/query remain zero. See
[attempt 02 conclusion](../../.codex-artifacts/task324-field-attempt-02/conclusion.md).

This is BLOCKED_LOCAL_ADMISSION_TOOLING / PARTIAL evidence, not a product failure.
The original script and failed receipt remain retained. The local correction checks
the exact ResDB package entry, resolved lock and runtime pins, and freezes current
manifest/lock/unrelated MCP configuration for before/after protection. Historical
settings/binding/profile/generation checks remain. User-added unrelated dependencies
are preserved rather than rolled back or treated as product drift merely because they
postdate an older installation receipt. The corrected candidate has not run on the target.

The product submission signatures used by a future admitted operator are
`EnqueueProductionExecutionProfileActivation(target, unityVersion, createdUtc)` and
`Enqueue(FastFullRebuild, unityVersion, createdUtc, 120000L)`. The earlier two-argument Full
notation is conceptual shorthand, not a reflection-call signature. Store construction
through reflection passes both `(projectRoot, null)` for the optional override.

### Authorized independent attempt 03 — published Full; evidence-tool STOP

The user authorized the corrected envelope, including autonomous local admission-tool
correction before any target write. Read-only admission passed; Goods scope replacement,
Formal Base activation and one configured 120-second Full completed. The Full acknowledged
published with 41 processed resources and a new generation. The next supplemental local
metadata command failed on PowerShell argument syntax; under the explicit post-write
first-anomaly rule the attempt stopped before creating a query bridge. Query calls and
bridge connections are zero. This is partial field evidence, not full gate PASS or a
product failure. [Attempt 03 conclusion](../../.codex-artifacts/task324-field-attempt-03/conclusion.md)
contains the exact effects, publication and read-only closeout.

Current next work is a separately authorized read-only query stage: re-admit the existing
publication, then one bridge and the fixed ten calls above. Do not repeat installation,
scope/profile/Full, Recovery or Unity restart. Earlier planned missing Full/scope effects
are historical; they have now occurred exactly once in attempt 03. Published-binding and
proposed query config are retained locally; future admission must verify current identity,
generation, pins, protected source state and empty controls before starting the bridge.

### Independently authorized ten-query stage — PASS

The user separately authorized the read-only stage. Fresh before/after admission and
fixed ten direct-stdio MCP calls passed with one normally closed bridge, no retry or
reconnect. The 32+9 search union exactly matches all 41 frozen identities. All success
responses bind one new config/generation. Material/Animation reads, two outgoing facts,
13 incoming references, eight-Animation filter, exact invalid_cursor rejection and
terminal status passed. Seven old-generation/installation checks, all 41 source/meta
pairs, current binding/profile/publication and Service owner remained stable.
No scope/profile/Full was repeated. Independent saved-evidence review PASS; see the
query-stage conclusion linked above. Earlier outstanding-authority paragraphs are history.

Nine successful responses report fresh/caught_up with observed=applied=0. All requests
used require_fresh=false where supported; this is point-in-time observed evidence, not
separate freshness or automatic-maintenance acceptance. Static watermark remains
not_observed. Evidence is actual direct stdio MCP, not registered-AI namespace acceptance.
