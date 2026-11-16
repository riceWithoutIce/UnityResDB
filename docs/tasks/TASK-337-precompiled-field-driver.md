# TASK-337: Precompiled acceptance driver

## Status

PASS_LOCAL_ONLY — local driver integration, two direct review repairs and focused re-review complete.

- Parent task / authorized stage: TASK-335/336 local precompiled adapter complete; user `继续` after the stated next local driver integration and sequencing step.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: one scenario-specific driver and source-bound offline integration checks; native metadata unavailable if not exposed.

## Objective

Connect the existing Material-addition acceptance sequence to the exact precompiled
request/result contracts. Remove dynamic payload generation and UI reflection from this
new driver route while preserving full independent wire expectations, effect ownership,
baseline/successor evidence gates, strict response attribution and stop behavior.

This is local driver implementation/integration, not a new live attempt. It completes the
caller side selected after TASK-336 rather than changing the product or observation rules.

## Scope

- Sole Coder writer: `.codex-artifacts/task337-precompiled-field-driver/`.
- Parent owns this card, engineering plan and protection/closure records outside that root.
- Small scenario-specific Python driver/request builder plus CLI or documented callable entry,
  local integration host/fixtures/controls, immutable input pins, concise usage and final seal.
- Route only the exact named `resdb_automation_v1(request_json:string)` and its six actions.
  No arbitrary C#, generic job framework, network tool client/server or transport discovery.
- Fixed sequence: readonly qualification/asset inspection and fresh baseline status, one copy,
  explicit supplied automatic-successor evidence, then fresh status/search/added get/added
  dependencies/texture reverse. Six product query submissions total, within eight domain slots.
  Bootstrap qualification obtains domain identity before inspect/query. A second planned
  qualification immediately before copy obtains its 120-second token; require unchanged
  target/domain/PID/start across both. This is not automatic expired-token renewal/retry.
- Runtime target/binding/assets/hashes/epochs/baseline come from supplied scoped evidence.
  Copy returns the only allowed added GUID; never substitute compile placeholders or historical IDs.
- Six queries require a known fresh domain or documented current-domain ownership leaving at
  least six free slots and no pending task. Qualification neither clears nor reports slot usage.
  Unknown capacity is an unresolved field prerequisite; do not add automatic reload/slot clearing.
- Reuse/pin the prior pure full-response and publication/addition oracle semantics where possible.
  A narrow explicit projection may bridge new adapter results to old validator input shape;
  retain the original raw adapter/MCP and IPC evidence rather than replacing it with projections.

## Authorization envelope

- Existing continuation covers this concrete local driver, ordinary technical choices, debugging,
  offline tests, direct regression fixes and stable focused review. No new external effect.
- Protect core and optional adapter source/meta/asmdefs/package, installed consumers/server/config/
  preferences, assets, Base/gap/epochs, and every earlier task/evidence. Do not rewrite old331 scripts.
- No installation, tool enablement/registration, Unity/MCP/HTTP/pipe calls, target/process probe,
  Unity launch/reload, Recovery/Full, actual resource mutation or evidence cleanup.
- Driver emits typed requests for an explicit transport boundary and ingests supplied responses;
  importing, rendering, dry-run or tests must not contact a target, load live snapshots or dispatch.
  Local fixture/compiler/host subprocesses are allowed and awaited with owned task-local output.
- No UI assistance currently needed. Escalate only missing decisive information, expanded
  meaning/scope, protected-state changes or important effects outside this existing stage.

## Constraints

- Preserve exact original serialized UTF-8 request bytes/hash, tool name, target/domain, operation
  ID, binding and response attribution. Output only one next request at a time; never emit later
  copy/query after failed/missing/malformed/foreign response or a stopped driver.
- Qualify/inspect success is identity/asset evidence, not freshness. Freshness must come from the
  full baseline/after wire oracle and publication evidence. Qualification lifetime remains 120s
  and five-second observation/gap unchanged; no automatic recovery or qualification extension,
  baseline rebuild, retry, reconnect or same-ID submit as a result-poll fallback.
- `query_submit` may already be terminal; handle either immediate completed or pending. Poll only
  `query_result` with its original ID/hash/binding; explicit bounded poll budget, no query resubmit.
  Raw wire must match full independent expected data/freshness for the corresponding baseline/
  successor generation, not just state/count or adapter's generation flag. An absent expectation
  cannot silently bypass validation. Fault/cancel/notfound/binding drift/oversize/malformed stops.
- Copy is emitted once and journal-owned. False/fault/unknown/lost response/post-copy validation
  failure must STOP, retain reservation/result attribution and never automatically replay/delete.
  A result lookup may disclose the same copy outcome; it is not permission to copy again.
- No post-copy product query before explicit matching successor proof is supplied: correct epoch,
  parent/new generation, added GUID/path/source/meta, complete coverage/semantic expectations,
  preserved old generation and callback/automatic maintenance provenance remain required.
- The local driver must not manufacture callback/receipt evidence or collapse old331 full proof
  to a few booleans. Make trust boundaries explicit if full filesystem proof remains an existing
  external validator invocation. Missing/failed proof holds or stops without a new effect.
- New inspect/copy result schema differs from old331 native DTO. Any compatibility projection
  must verify exact source/destination/digest/GUID/fileID before producing that DTO and label it.
- Own all driver state/events/output, bound retention and fail closed on reused output/ambiguous
  restart. No automatic resume of emitted copy/submit after crash/loss; no unowned temporary files.
  Prefer a small transparent state machine over a new persistent execution platform.
- Scenario is data, not a product fixture hardcode. No live target or tool call on import. A missing
  tool stops the caller; do not use execute_code or silently change tools/routes as fallback.
  Qualify the normalized adapter response boundary separately from the actual MCP transport
  envelope. Retain original supplied bytes/hashes; no permissive recursive unwrapping or claim
  that local fixtures establish actual live custom-tool envelope/discovery behavior.
- Coder sole writer. Verifier reads only a stable Result, with narrow autonomous repair/recheck.

## Non-goals

Consumer installation/transport enabling, actual live calls or resource changes, redesign of the
query/copy contracts, broad maintenance matrix, performance/freshness/release acceptance.

## Acceptance Criteria

- [x] Typed precompiled driver route maps all old331 dynamic inspect/query/copy/completion steps, with runtime values as data and no dynamic fallback.
- [x] Exact request and raw response ownership, bounded same-task polls, six query ordering and runtime added GUID substitution; no premature post-copy query.
- [x] Full independent wire expectations and explicit unchanged publication/callback/successor evidence boundary; no fake freshness/pass projection.
- [x] Copy unknown/fault/lost response, foreign identity/hash/binding, query fault/cancel/mismatch, capacity/poll expiry and stopped/restarted state refuse without duplicate effects.
- [x] Local end-to-end driver exercised against exact shipped adapter code with transparent native/core substitutes, plus meaningful driver failure controls and source/preservation seals.
- [x] Stable independent focused review complete; no real target access/effect and remaining integration prerequisites honestly disclosed.

## Gate Classification

- Functional hard gates: duplicate or unowned effect/query, missing full oracle, wrong target/identity/
  generation, hidden target access/fallback, skipping successor proof or falsely declaring field PASS.
- Functional verdict: PASS_LOCAL_ONLY on the repaired sealed source.
- Evidence status: COMPLETE for scoped generated local integration; actual external validator,
  transport/installation/live callback/successor/freshness remain DEFERRED.

## Verification

- Coder supplies `python .codex-artifacts/task337-precompiled-field-driver/run-controls.py <new-output>`
  (or equivalent explicit task-local command) and source/contract pin verification before handoff.
- One successful driver→actual adapter-code scenario, explicit native/core/transport fixture boundaries;
  scoped malformed/foreign/pending/fault/unknown/latency/poll/state sequencing controls.
- Do not rerun unrelated product/Unity/full-repository suites. Rebuild the small adapter host only
  if needed for this integration; no code changes or repeated336 suites absent a concrete concern.
- Preserve failures and correct local implementation/fixture/wiring autonomously. Local plans are
  adjustable, not new user approval limits; stop expanding once scoped validation/review pass.

## Result

Delivered a scenario-specific offline Driver with exact precompiled request emission, immutable
raw request/response attribution, bounded same-task result reads, two planned qualifications,
one copy, supplied successor gate and six ordered product queries. It has no network/tool client,
live target access, dynamic payload or UI fallback. Output is new, bounded and task-owned; no
automatic resume after ambiguous emitted work. Runtime GUID flows only from the attributed copy.

The complete wire oracle ports pinned pure331/326 semantics without target-bound imports.
Full before/after outputs and pinned command/input/output provenance are required. The driver
does not attest caller execution of snapshot331: filesystem/SQLite/install/containment checks
remain the external validator's responsibility. Original MCP bytes remain opaque; actual
transport normalization is separately unqualified. Final driver status is
`sequence_complete_with_supplied_evidence`, never field PASS; final field protection/worker/
pending/retained-generation closure and independent evidence review remain external obligations.

Original controls-04 passed 36/36 but review found P1 (requiring truthy full_proof despite real
no-Full snapshots returning null) and P2 (lexical output containment allowed parent traversal).
Both are repaired: explicit null matches real snapshot shape, automatic Incremental provenance
checks remain unchanged; traversal rejects before writes and canonical containment is checked.
controls-05 passes 41/41, including actual adapter engine integration with two qualifications,
one fixture native copy and six fixture core query starts. source-seal-02 binds 11 members and
29 pins; all 178 protected core/adapter files remain unchanged. Original results, report and
11-member source archive remain preserved. Focused two-finding re-review PASS_LOCAL_ONLY.

Native roles inherited parent model/reasoning; exact backend metadata unavailable.
See [closure](../../.codex-artifacts/task337-precompiled-field-driver-closure.md),
[final review](../../.codex-artifacts/task337-precompiled-field-driver-review-02.md), and
[repair Result](../../.codex-artifacts/task337-precompiled-field-driver/result-repair-01.json).

## Next

- Actor: Planner for the next concrete integration envelope.
- Action: prepare optional package delivery, actual tool discovery/enabling and exact MCP response
  normalization in one bounded integration plan; keep already-complete local driver checks.
  Actual consumer effects require their applicable authorization and do not resume old STOPs.
