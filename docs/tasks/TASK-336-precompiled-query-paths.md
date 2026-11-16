# TASK-336: Precompiled inspection and query paths

## Status

PASS_LOCAL_ONLY — implementation, bounded validation and independent focused review complete.

- Parent task / authorized stage: TASK-335 local adapter complete; user `继续` after the stated next step to remove remaining inspection/query cold compilation.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: extend the existing optional adapter at one coherent inspection/query boundary. Exact native execution metadata is disclosed if unavailable.

## Objective

Remove runtime C# compilation and Project Control UI manipulation from the remaining
TASK-331 asset inspection and five supported Formal Base query operations. Reuse the
existing product query runner, preserving identity, binding, complete wire responses,
async ownership and the TASK-335 guarded-copy/no-replay guarantees.

Hypothesis: TASK-332 measured cold compilation dominating one native sample; TASK-331
inspection and query submission/result payloads still compile dynamically. A fixed
parameterized Editor entry removes that compiler work, without claiming five-second
runtime timing or end-to-end freshness. Local exact-source compilation and native-edge
controls can validate implementation, not actual Editor discovery/callback performance.

## Scope

- Primary package: `Packages/com.rice.unity-resdb.mcp-automation/`.
- Coder-owned artifacts: `.codex-artifacts/task336-precompiled-query-paths/`.
- Parent owns this card, engineering-plan updates, before/after protection seals and closure.
- Extend the same disabled `resdb_automation_v1(request_json:string)` tool with narrowly
  typed asset inspection and query submit/result actions; no generic operation framework.
- Query operations: status, get_base, search_base, base_dependencies, base_references.
  Support current bounded page arguments and expected-generation binding as appropriate.
- Product config/runner types are internal. Use fixed, exact-signature, closed reflection
  only on known core config read/match/getters and FormalBaseQueryRunner.Start/StartPage.
  No caller-supplied assembly/type/member names, UI fields, compiler or protocol clone.
- Update package README, validator, metadata inventory and source seal; preserve earlier evidence.

## Authorization envelope

- Source: user continuation within the selected precompiled local integration goal and
  standing autonomous implementation/self-check/direct-fix authorization.
- Implement, debug and validate locally, including normal dependent adapter changes and
  narrow review repairs. No new user decision is required for those technical choices.
- Protect existing core source/assembly/package, installed consumers/server/config/preferences,
  assets/meta, Base/gap/epochs and all prior evidence. Parent archives the TASK-335 adapter
  snapshot before edits. Existing necessary compile references may be read without live calls.
- No installation, enabling/registration, persistent environment changes, Unity/MCP/HTTP calls,
  process probes, Unity launch/reload, Recovery/Full, actual named-pipe query or resource change.
  Offline compiler/host processes with isolated outputs are part of the authorized validation.
- No user UI interaction or decisive missing information currently required. Escalate only
  expanded goal/meaning, protected-state changes or important uncovered external effects.

## Constraints

- Preserve TASK-335 strict JSON/path/identity/context guards, qualification/copy semantics,
  durable reservation before final guard, no ambiguous replay, existing five-second observation
  rule, core independence and opt-in tool metadata. No fixture identities/paths in shipped code.
- Inspection is readonly: validate explicit bounded asset semantics/source/meta/dirty/GUID/fileID
  and destination absence, return attributable data without journal/directory creation or copy.
  Share existing guard logic where suitable; do not infer Service freshness from observing state.
- Query submit/result validate exact current root/Unity/process/domain and project/instance/config.
  Read configuration through the product's pure read path, require MatchesProject(root,actualUnity),
  compare full RecordSha256 at submission and result disclosure, not only compatible config hash.
  Malformed/missing/binding-changed configuration refuses without adopting/repairing it.
- Use core Start/StartPage and their wire validation; do not touch UI values or auto-start Service.
  Fail closed on unavailable/ambiguous signature. Reflection discovery stays outside copy guards.
  The exact runner is UnityResDBFormalBaseQueryRunner; the similarly named older
  UnityResDBExternalQueryRunner is retired. Preserve full successful response text; failed
  core tasks expose their exception type/message, not necessarily the original failure wire bytes.
- Submission must return promptly with an owned token; never block Editor waiting on network/task.
  One in-flight query, bounded domain-owned retained slots and complete bounded responses; refuse
  capacity rather than silently evict. Same ID/payload returns same owned state; conflict refuses.
  No automatic query retry/reconnect. Result reads must not start a query. Reload invalidates
  domain ownership and requests cooperative cancellation; observe faults/dispose owned tokens,
  without claiming cancellation proves a server never received the readonly query.
- Capture complete result/error, request identity and expected-generation relationship. Never
  truncate and report success or substitute generated response evidence for a real product result.
- Coder sole package/artifact writer; Verifier reads stable Result only. Ordinary implementation
  and proportionate validation choices remain adjustable; no AI-authored iteration approval gate.

## Non-goals

Consumer delivery, actual tool visibility/enablement, live query/copy/callback/successor,
Recovery/Full automation, performance/freshness acceptance, generic reflection or arbitrary C#.

## Acceptance Criteria

- [x] Complete remaining TASK-331 inspect/query submit/result path map and typed data contract; no runtime compilation/UI state mutation in the new route.
- [x] Fixed core config/runner seam verifies exact signatures, readonly configuration, target/full binding and complete response handling; no core edits.
- [x] Bounded nonblocking query ownership, conflict/capacity/pending/completed/fault/cancellation/reload behavior; result lookup never submits and no hidden retry.
- [x] Actual-source offline controls cover input/target/config/path/asset rejection and no writes, async lifecycle, response/generation/binding drift and preserved guarded-copy regressions with explicit substituted boundaries.
- [x] Exact shipped sources compile against existing Unity/MCP contracts, optional package validator/seal passes, core protection seal unchanged.
- [x] Stable independent focused review and any narrow direct fixes/recheck complete; evidence limits and remaining live prerequisites disclosed.

## Gate Classification

- Functional hard gates: wrong target/binding/result attribution, blocking Editor wait, replay,
  unbounded/unowned query task or result, hidden UI/compiler/core mutation, copy-guard regression.
- Functional verdict: PASS_LOCAL_ONLY.
- Evidence status: COMPLETE for scoped local implementation/isolated checks; real core invocation,
  Unity import/dispatch and transport remain DEFERRED and are not represented by substituted controls.

## Verification

- Coder supplies task-local `build.py <new-output>`, `run-controls.py <new-output>` and optional
  package `Tools~/verify_package.py --output <new-seal>` commands before stable handoff.
- Execute actual shipped parser/engine/ownership code; substitute only declared native/core
  transport boundaries. Qualify fixed reflection against exact core source/available assembly,
  disclosing where no real core execution occurred. No Unity or named-pipe connections.
- Adjacent regression: existing TASK-335 guarded-copy host controls on the changed adapter.
- Preserve failure outputs and earlier snapshots. Build/fixture/signature issues and direct
  regressions are autonomous corrections; stop expanding once scoped checks/review pass.

## Result

Added precompiled `inspect_assets`, `query_submit` and `query_result` to the existing opt-in tool.
The fixed core bridge is limited to pure configuration read/match/getters and the current
FormalBaseQueryRunner. Query ownership is domain-bound with eight retained slots and one
in-flight task, no blocking Editor wait or automatic retry/eviction, and cooperative reload/quit
cancellation plus observed settlement/disposal. Successful wire text is retained unchanged;
failed core tasks expose exception type/message. Expected generation is response validation,
not a server-side generation pin.

Final build-02 compiles seven exact shipped sources against available Unity/MCP/Newtonsoft
references (exit 0). controls-06 passes 47 query/inspection cases and 70 adjacent guarded-copy
cases; seam-02 passes 11 exact-signature substitute contracts, one wrong-signature rejection
and one actual installed-core metadata-only check. The latter invokes no core constructor,
getter, runner or pipe. package-seal-01 covers 22 members/11 metas; all 156 protected core files
and inventory remain unchanged. Earlier control failures and fixture corrections are preserved
in the coder handoff. The prior 18-member adapter source snapshot was archived before edits.

Independent focused review PASS_LOCAL_ONLY, no remaining agreed-scope finding. Both native
roles inherited the main model/reasoning; exact backend execution metadata was unavailable.
See [closure](../../.codex-artifacts/task336-precompiled-query-paths-closure.md),
[review](../../.codex-artifacts/task336-precompiled-query-paths-review-01.md), and
[coder Result](../../.codex-artifacts/task336-precompiled-query-paths/result.json).
No consumer/install/registration/Unity/MCP/pipe/resource operation was executed. Actual
consumer callers still use their prior routes until explicitly rewired; no live/performance/
freshness or complete field-workflow acceptance is claimed.

## Next

- Actor: Planner/Coder for the next bounded integration slice.
- Action: wire the local acceptance driver to the strict precompiled requests and owned query
  results, validate its sequencing/binding without a real target, then identify actual tool
  discovery/enabling and consumer effects separately. Do not replay historical stopped attempts.
