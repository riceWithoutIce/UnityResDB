# TASK-216: Authorization workflow

## Status

COMPLETE / DOCUMENTATION PASS — 2026-11-06. User approved reducing manual approvals after the read-only alignment. Historical fine-grained safeguards addressed earlier model limitations; future approval boundaries follow actual effects and existing authorization, not a model label. No live acceptance is resumed.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.standard.
- Verifier: resdb.verifier.standard.
- Reasoning: inherit main session at dispatch; disclose unavailable backend metadata.
- Selection reason: three directly related policy documents, one writer then narrow read-only consistency review.

## Objective and scope

Update only `docs/workflows/lightweight-development-workflow-v1.md`, `docs/contracts/session-profile-routing-v1.md` and `docs/tasks/TASK-TEMPLATE.md` to make authorization follow the agreed goal and effects. Coder may append this task's Result; parent records final review. Preserve unrelated text and all historical tasks/evidence.

## Required behavior

- One authorization includes implementation, ordinary technical decisions, local debugging, fixture/path/pin/output wiring corrections, proportionate self-checks, direct regression fixes and automatic role handoffs. Do not ask again for already authorized actions or for AI-authored administrative bookkeeping.
- Add a compact authorization-envelope section: target/scope/effects/protected state, autonomous work, necessary user UI interactions, material escalation conditions, and explicitly bounded live attempts/call budgets when applicable. No additional universal checklist or approval stage.
- Distinguish user interaction from authorization: ask user to perform required UI clicks under an approved sequence without reauthorizing each click. An authorized external effect does not become a new approval merely because it occurs in a later stage.
- Local ordinary development checks default to AI-managed proportional iterations; avoid arbitrary fixed run counts or ten-minute timers that create approval gates. Communicate meaningful delays and stop/escalate for real scope, resource/cost or correctness/semantic issues, user-stated hard limits or unproductive looping. No unlimited retries or weakening checks.
- Verifier stays read-only. In an authorized development/fix task, parent routes findings back for in-scope repair and focused recheck autonomously. Standalone independent review remains review-only; risk acceptance, deferral of required behavior, contract changes and unapproved effects remain user decisions.
- Strict first-anomaly STOP remains for frozen live attempts. Failed attempt evidence is immutable. Local tooling can be repaired under the development grant after live closure, but no unapproved live rerun/reconnect. A new attempt always has independent evidence and a fresh per-attempt budget; one explicit envelope may preauthorize bounded multiple attempts with fixed conditions/total effects. A new task number or evidence directory alone is not an approval trigger. Do not invent such multi-attempt authority for existing TASK-212/214/215.
- Keep user confirmation for missing decisive information, expanded objective/meaning/guarantees, changes to protected state and important external effects not already covered. Preserve deletion/deployment/server/send/Unity ownership and publication boundaries. Do not assert every reversible local operation or read always needs confirmation.
- Align contradictory routing, responsibility, review, budget and handoff wording in the three files. Existing explicit historical one-run/call/stop limits are not retroactively broadened; no live restart from this documentation task.

## Verification and delivery

Use targeted reads/searches and Markdown link/section consistency checks only; no code tests, live target, Unity/MCP, SDK/network or version-control commands. Independent review checks the three-file policy consistency and agreed boundaries, not the entire repository. Coder Result identifies changed sections, checks, limitations and next actor. No fixed local iteration-count approval gate for this documentation task; stop when the agreed change and narrow review are complete. No new runtime resources or generated test framework; repository maintainer owns retained documents through normal repository lifecycle.

## Next

Coder implements; stable Result automatically triggers narrow read-only Verifier.


## Coder Result — 2026-11-06 PASS / stable

Changed only the three authorized policy documents and this Result. Workflow: added compact Authorization envelope; aligned execution routing, Responsibilities and trust, Verification budget, repeated-repair decision routing and Handoff. Routing contract: aligned subagent grant, UI interaction, explicit multi-attempt authority and in-scope finding repair/recheck. Template: added compact envelope fields, replaced default ten-minute/run-count gate with proportional local iteration and explicit user/operational limits, and aligned Constraints/Result.

Checks: targeted reads/searches confirmed obsolete universal ten-minute stop and user-decides-all-repair wording removed; three-document Markdown relative file and section links passed via a small read-only Python text check. Read the edited responsibility/budget/routing clauses for consistent development-versus-independent-review semantics. No code tests were needed or run.

One grant includes implementation/technical decisions/debugging/path-pin-output-fixture correction/proportionate checks/direct regressions and handoffs. In-scope development findings route automatically through Planner; independent review cannot repair or dispatch Coder. Risk acceptance, deferral of required behavior and contract/meaning changes remain user decisions. UI interaction is distinct from approval. AI-authored estimates do not become approval gates, while explicit user hard limits bind. Frozen live attempts retain first-anomaly STOP and immutable evidence; another attempt needs independent root/fresh budget and actual authority, including explicitly bounded multi-attempt envelopes where granted. TASK-212/214/215 are expressly not broadened/resumed.

Retained deletion/deployment/publication/server/send/Unity ownership, exclusive writer, no foreign process termination, memory/wiki, protected-state and version-control boundaries. No historical task/evidence, global memory or live state was modified. No runtime process/resource/framework was created; repository maintainer owns retained documents through normal lifecycle. Actual backend model/reasoning introspection unavailable; inherited dispatch settings used without override.

Completed: Three-document authorization policy alignment and proportionate text/link checks PASS; writer released.
Next actor: Verifier
Next action: Read-only narrow consistency review against TASK-216 requirements; Planner may autonomously route any in-scope correction/recheck.

## Independent Verifier Result — 2026-11-06

Functional verdict: PASS. Evidence status: COMPLETE (document review only). No blocking finding.

All three documents consistently express goal/effect authorization, autonomous implementation and proportionate checks, automatic in-scope development-finding repair/recheck, independent-review read-only limits, user risk/meaning decisions and UI interaction without repeated approval. User hard limits, frozen live first-anomaly STOP, independent per-attempt evidence/budget and explicit bounded multi-attempt authority remain. TASK-212/214/215 are not resumed. Unapproved external effects, deletion, Unity ownership and publication boundaries remain protected. Template and relative file/section links are consistent.

Verifier used targeted reads/searches only; no file writes, code tests or live operation. Backend model/reasoning metadata unavailable; inherited settings used. Parent records this returned review. No new live resource was created; repository maintainer owns retained documents through normal lifecycle.

Completed: Three policy documents updated and independent narrow review PASS.
Next actor: Planner.
Next action: Apply this authorization granularity to subsequent work; historical stopped attempts stay stopped and no operational action is authorized by this documentation closure.
