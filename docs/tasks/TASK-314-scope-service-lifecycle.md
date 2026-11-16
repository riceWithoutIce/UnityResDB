# TASK-314: Published scope replacement through the normal product lifecycle

## Status

LOCAL_SELF_CHECK_PASS / INDEPENDENT_REVIEW_PENDING. Parent: ENGINEERING_PLAN E3;
TASK-311/313 local capability and candidate.
TASK-312 remains STOP; this task does not resume or reset that field attempt.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: native main-session inheritance at each dispatch; no override. Exact
  backend model/reasoning metadata unavailable, do not assume a hidden value.
- Selection reason: existing UI/Editor supervisor/Service lease/transition lifecycle
  integration, with failure and ownership boundaries. One Coder owns implementation;
  stable output goes to an independent narrow read-only Verifier.

## Objective

Make published scope replacement a normal product flow instead of an uncallable internal
API. The product must bind the user-reviewed receipt, gracefully stop only the admitted
project Service when idle, confirm quiescence, suppress relaunch during the transaction,
call the reviewed TASK-311 store path, and restore normal supervision under the resulting
binding. Retain explicit profile reactivation and Full-baseline requirements and old Base.
No ad-hoc field reflection runner or force-kill workaround.

## Scope

Primary locations: Editor ProjectWindow, ProjectServiceSupervisor and ServiceLaunch;
ControlStore/ProjectBindingTransition only where needed for receipt/lifecycle integration;
Service graceful shutdown/admission/lease paths if no safe existing route exists; focused
tests and lifecycle/product-flow documentation. Reuse current control/identity/ownership
primitives. Necessary direct dependencies may be included and disclosed.

Protected: all real Unity projects/processes/MCP sessions, old TASK-305/313 releases,
historic STOP/evidence, old Base/generations, global configuration and unrelated changes.
No ZT/ResdbTest filesystem access or mutations; no Unity launch, MCP probe/reconnect,
consumer installation, network, resource modification, Full or real query acceptance.
Local isolated fixture processes/tests are permitted with exact ownership and cleanup.

## Authorization envelope

User's current "ok 继续" advances the stated next product work: normal UI and Service
stop/resume integration and its proportionate checks. Existing development authorization
covers implementation decisions, focused tests, direct fixes and independent review.
This task creates no authority for a further install or field attempt. A changed binding
still requires explicit reviewed user apply; no automatic scope/profile/Full or silent
reset of observation evidence. Escalate only genuine semantic/guarantee expansion or
important external effects; do not ask for routine implementation choices.

## Required behavior

- Use the normal Project Control entry, showing old/new reviewed scope, retained published
  generation, baseline/profile requirements, and clear loading/disabled/error/terminal
  feedback. Preview-only remains side-effect-free. Route published Base to the new API;
  preserve the legacy no-published-Base behavior.
- Before shutdown, admit exact project/instance/config, owner launch/PID/start and runtime
  identity. Refuse unknown owners, malformed state, stale receipt, pending/claimed commands,
  active worker or incompatible transaction. No clearing control slots to obtain admission.
- Use a bounded graceful Service shutdown request, bound to the admitted owner and binding,
  with terminal status. Idle is not stopped. Confirm process exit AND exclusive locks can
  be acquired before committing. Never kill a process, close unrelated reader/bridge or
  bypass locks. Late, timed-out, duplicate or stale shutdown signals cannot affect a new owner.
- Relaunch suppression has a named owner/lifetime and deterministic release/recovery for
  success, refusal, cancel, error, Editor reload/exit and interrupted apply. No unowned
  durable intent, silent replay/auto-apply on reload or permanent disabled supervision.
- Revalidate preview/active-pointer/config at commit with existing TASK-311 checks. Keep
  old generations/readers. A precommit failure retains the old binding/active and restores
  ordinary supervision when safe. A postcommit failure reports committed state and the
  remaining recovery step; do not falsely roll back or hide primary/cleanup errors.
- Restart/reuse follows the authoritative resulting binding and normal readiness gates;
  report restart failure explicitly. Never auto-activate Formal Base or submit Full.

## Acceptance criteria

- [x] Normal UI path selects the right old/new store entry and revalidates review receipt.
- [x] An isolated idle Service can gracefully exit, release its owned lease and query
  listener/handles, remain suppressed through replacement and resume normal readiness.
- [x] Focused negatives cover stale/wrong owner or config, owner replacement, active/pending
  work, timeout/late request, lock contention, duplicate/cancel and transition failure.
- [x] Success/refusal/error/reload ownership handling leaves no unowned live process,
  listener, stale suppression or orphan temporary state; retained records have terminal
  owner/retirement conditions. Old active/generations remain byte-stable where required.
- [x] Actual affected Editor graph compiles against Unity 2022.3.47f1 references; changed
  Service compiles; focused actual product-code/isolated-process evidence matches claims.
- [x] Update lifecycle/UI documentation; freeze source/evidence for independent narrow
  review. Distinguish standalone/isolated evidence from native Unity/field/MCP/freshness.

## Verification

Use existing focused contract and standalone integration entrypoints or a narrowly scoped
extension exercising the actual new coordinator/Service path. Do not build a generic
execution platform, use UI-text-only assertions as functional proof, run full regression,
or claim Unity-native rendering/callback behavior from standalone compilation.
Local technical plans/check iterations remain adjustable; preserve failures and stop
expansion once the stated checks pass. Packaging/consumer installation are separate from
this product capability result; local build artifacts live under
`.codex-artifacts/task314-scope-service-lifecycle/` and have explicit owner/retirement.

## Gate classification

Functional hard gates: wrong owner shutdown, changed/unreviewed scope, old Base loss,
commit while Service/workers own the locks, false success, unowned suppression/process,
unhandled transaction/cleanup failure or missing required terminal result.
Evidence warnings: native Unity UI, real target deployment, freshness, Full/query and
whole-ZT scope remain unrun and cannot be inferred from local PASS.

## Result / Next

Normal window routing, owned stop protocol, Service host admission/normal return and
Supervisor suppression/apply/readiness integration are implemented. Final r04 focused
controls pass 18/18; actual isolated child host graceful exit/lease release/scope commit/
new-binding host/query readiness/cleanup pass. The coordinator's pre-first-Base Stopped
phase may coexist with a live idle Service, so admission requires Idle or Stopped plus
zero work, unpaused and not closing; actual process exit remains mandatory before Apply.
Final actual Editor Unity47 compile and production Service/harness builds pass with zero
warnings/errors. r01/r02 failures are retained. No native Unity/field/MCP/install/network,
Full or freshness evidence is claimed. Formal-host loop insertion compiles; isolated host
execution covered the non-Base host. Source and result are frozen under
`.codex-artifacts/task314-scope-service-lifecycle/`, with conclusion.md explaining exact
evidence boundaries. Product docs: Documentation~/scope-replacement-lifecycle.md.
Independent narrow review follows; no field attempt is started by this task.
