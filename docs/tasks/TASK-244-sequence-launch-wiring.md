# TASK-244: Wire the verified phase sequence into attempt preparation

## Status

DONE

- Parent task / authorized stage: TASK-243 completed offline tooling repair; user said "ok 继续" after its PASS.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at each role's dispatch
- Selection reason: launch-path/proof wiring must preserve the independently verified recovery state sequence. Registered model: gpt-6.1-sol.

## Objective

Prepare a concrete successor field bundle using TASK-243's stable observer, caller, driver, collector and pinned dependencies, instead of TASK-242's historical launch defaults. Rehearse the actual preparation/configuration output offline and write a reviewable proposed next live card. No live attempt is started by this task.

## Scope

- Primary output: `.codex-artifacts/task244-sequence-launch-wiring/`, this task card, and one proposed live card using the next historically unused task number (check before creation).
- Read-only inputs: TASK-243 configure_sequence.py, README, candidate pins, stable snapshot and behavioral fixture helpers; TASK-242 prepare242.py/prepare_core.py, snapshot/admission scripts; necessary TASK-217/219 dependencies only.
- Correct directly needed preparer/snapshot/admission/phase-proof/launch wiring in successor files. Pin transitive critical dependencies. Reuse stable TASK-243 files rather than modify or unnecessarily duplicate them. Use absolute interpreter paths in emitted commands.
- Preserve all historical cards/evidence and the frozen TASK-243 candidate. Product source, external Unity projects, processes, controls, inputs, configuration, profile, published Base and unrelated dirty state are protected.

## Authorization envelope

- Source: user's continuation of the completed offline repair and proposed next-step preparation.
- Effects: repository-local implementation and synthetic fixture rehearsal; autonomous direct repairs and independent stable-result verification. A proposed card records scope only, grants no live effects.
- New effects requiring a later decision: a fresh live attempt on ResdbTest_0 (target reads, helper/bridge launch, one Recovery, one Full and four calls) is outside this task. No target inspection or process lookup now.
- User interaction: none for local preparation. The proposed future card separates one authorization decision from necessary Recovery/Full UI assistance.
- Prior single-attempt grants remain exhausted/stopped; do not reuse TASK-242 quota. No install/restart/reconnect/Retry Service is proposed.

## Constraints

- Coder is sole writer; parent does not review changing implementation. Stable result triggers independent read-only Verifier automatically.
- Keep TASK-243 authority/readiness/receipt/proof/STOP semantics and product 250ms queue-lock/five-second rules unchanged.
- Do not invoke real-target snapshot, admission, classifier, driver or collector. Test actual local preparation/configuration entry with synthetic sealed input or clearly injected offline adapter; do not label stubs as field acceptance. Avoid new generic orchestration framework or repeating TASK-243's whole suite without a relevant change.
- Use distinct new attempt/snapshot roots in proposed commands, and prevent reuse or overwrite. Create the publication lock before helper startup. A pinned, explicit manifest supplies observer/guard/driver/collector/caller/proof paths; legacy fallback must not be emitted.
- Document active user waits: start bounded caller, require fresh matching ACTION_READY before prompt, stay active and immediately withdraw UI instruction at STOP. An old printed readiness is not lasting permission. First anomaly stops that attempt; no retry/reconnect.
- Local fake resources, if any, have one owner and close on all exercised exits. Retained artifacts have repository-maintainer ownership, regression/preparation purpose and retirement when superseded. No historical cleanup or version-control publication.

## Non-goals

- New product behavior, new live acceptance, broad audit, installation, Unity startup/shutdown, contention-cause proof or freshness claims.

## Acceptance Criteria

- [x] Actual preparation/configuration output is rehearsed offline with the real three-directory layout and a new owned root; original inputs remain unchanged.
- [x] Every relevant generated command resolves to the verified successor implementation or an explicitly pinned necessary dependency; guard/classification/phase proof entries cannot silently use obsolete assumptions. If a dependency is unnecessary, omit it and state why.
- [x] Focused tests reject wrong pins/paths, pre-existing roots or started/armed state, and missing readiness prerequisites at the actual relevant entry points. Reuse prior behavior tests as evidence; do not mirror implementation in a toy model.
- [x] Proposed live card states target, protected state, one fresh attempt/connection, four fixed calls, one Recovery, one Full120s, first-anomaly STOP, budgets, helper ownership and closure, UI sequencing and evidence limits. It is concrete and remains PROPOSED awaiting new live authority.
- [x] Independent focused Verifier passes the stable output and records exact commands/evidence/limits.

## Gate Classification

- Functional hard gates: correct pinned paths, one-root staging, authority/readiness sequencing and safe proposed live order.
- External prerequisite: fresh live authority before any target operation; no such operation here.
- Evidence warning: offline preparation success is not target admission or live/freshness acceptance.
- Functional verdict: PASS
- Evidence status: COMPLETE (local preparation scope)

## Verification

- Actual local successor preparation/configuration entry on fresh synthetic data; focused negative wiring/ownership controls and supplemental compile checks as appropriate.
- Local iterations are AI-managed and proportional. Preserve initiating failures. Do not expand into unrelated suites.

## Result

Coder stable local result: focused 15/15 PASS, Python compile PASS and two
PowerShell scripts AST parse PASS. Exact final run:
`.codex-artifacts/task244-sequence-launch-wiring/rehearsals/1794148730765559000/`.
Read coder-result.json, README.md, iteration-notes.md and stable-coder-snapshot.json
for exact commands/hashes/dependencies/limits. Synthetic adapter and injected
process boundary are explicitly labeled; no target admission, process lookup,
Unity/MCP/helper launch or real action occurred. All TASK-243 candidate source
hashes match their frozen manifest. No local child/thread resources were created.

Necessary direct dependencies corrected: successor admission/snapshot/admit,
exclusive sealed phase proof builder, driver config/root binding and guard root.
TASK-243 observer/caller/configure/collector remain directly reused. Legacy
classifier omitted; TASK-243 finish classifies only diagnostic phase sequence.
TASK-219 procedure's old-build authority rule is retained in sealed successor;
its unused overwriting CLI is omitted. Product source/history/unrelated state
were not edited. TASK-245 proposed card uses new owned paths and no live authority.

Profile resdb.coder.deep; registered model gpt-6.1-sol; reasoning inherited natively
with no override, actual numeric setting unavailable. Independent Verifier pending.

## Next

- Actor: User / Planner
- Action: decide whether to authorize the concrete proposed TASK-245 fresh live attempt. No target operation has started; TASK-242 remains stopped.

## Independent Verifier Verdict

**PASS; no actionable findings within the integration scope.** Profile
`resdb.verifier.deep`, registered model `gpt-6.1-sol`, reasoning inherited without
override. Actual runtime model/numeric reasoning metadata unavailable to role.

- Stable manifest SHA-256
  `b105b51848004116eb037821c11a7068803b1754bdc0041e52821df5415d2f9a`:
  all 18 bound files matched. `launch244.verify_pins()` passed 35 dependencies;
  pins hash `a973fbbdd4d8d62ed95114f7c11af61651dab4f643d296d41b2af02ae020abc0` matched.
- Independent command:
  `D:/python/python.exe .codex-artifacts/task244-sequence-launch-wiring/focused_controls.py`.
  **15/15 PASS**; new retained evidence:
  `.codex-artifacts/task244-sequence-launch-wiring/rehearsals/1794148859271189900/result.json`.
- Reviewed actual exclusive staging, publication-lock-before-helper order,
  absolute pinned argv, explicit driver/guard root adapters, snapshot/admit/proof
  commands and proposed TASK-245 sequence. Synthetic adapter cannot seal field gates.
  TASK-243 observer/caller/configure/collector remain directly reused and unchanged.
- Independent proof derives expectations from separately captured hashed native
  bytes; phase 3 binds receipt links/copies, epochs, parent/successor generations,
  database hash and read-only SQLite build epoch. It does not consume MCP answers.
  The conservative empty-journal diagnostic scope is disclosed, not a complete
  independent product freshness validator.
- TASK-245 remains PROPOSED: no target reads/process lookups/helpers/children,
  Unity/MCP calls or live actions were performed. Python compile and PS AST
  evidence were inspected; real target scripts remain unexecuted. Only the new
  Verifier-owned rehearsal root was written. Local success does not prove real
  admission, OS identities, field lifecycle, Unity/MCP behavior or freshness.

Planner accepted the scoped verdict and closed the local preparation task.
