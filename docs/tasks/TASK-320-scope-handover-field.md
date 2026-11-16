# TASK-320: Prepare and execute the scope-handover field sequence

## Status

LOCAL_PREPARATION_PASS / INDEPENDENT_REVIEW_PENDING / FIELD_NOT_AUTHORIZED.
Parent: ENGINEERING_PLAN E3, TASK-317 blocked preparation, reviewed TASK-318 repair and
TASK-319 distribution. TASK-312 remains STOP; earlier TASK-316 failures stay separate.

## Execution Profiles

- Execution mode: subagent for local preparation; Planner alone performs approved effects.
- Coder: resdb.coder.deep, sole writer of this card and new task-local preparation.
- Verifier: resdb.verifier.deep, stable-result narrow read-only review.
- Reasoning: native main-session inheritance, no override; exact backend metadata unavailable.
- Selection reason: installed binary/source binding plus scope/profile/generation ownership.

## Objective

Prepare a concrete, reviewed upgrade and native product-flow check for the scope handover
that TASK-318 repaired. After one consolidated authorization, upgrade ResdbTest_0 from
TASK-315 to TASK-319, replace the published scope from Assets to Assets/ResdbSmoke, explicitly
activate Formal Base, submit one Full with a 120-second configured stop budget and check
stored Base using at most seven normal Unity Query operations. No resource content changes.

## Scope and authorization envelope

The current continuation authorizes local preparation, necessary corrections and proportionate
checks. This preparation has not read the target, inspected/started processes, used Unity/MCP,
installed, used the network or changed resources. TASK-316's selected target authority was
install/read-only admission only; that installation is complete. TASK-317 never acquired its
proposed scope/profile/Full authority. Therefore one consolidated decision must precede these
new effects, rather than repeatedly asking for each technical step:

1. One exact backup and supported TASK-319 runtime install, plus the matching Editor package
   binding. At most one normal target Unity close/reopen, with user assistance as needed.
2. One authoritative settings change: coverage.roots ["Assets"] -> ["Assets/ResdbSmoke"],
   preserving empty excludes and every other setting; one reviewed product scope Apply.
3. One explicit Formal Base reactivation after the new binding, one explicit Full (120 s).
4. Up to seven stored Base UI reads with Require fresh=false, within the same published
   generation. No new stdio bridge or registered-tool invocation acceptance is claimed.

Proposed target: G:/RiceProgram/Test/ResdbTest/ResdbTest_0; Unity 2022.3.62f3.
Candidate: dist/0.3.0-preview.1-task319-scope-handover. Precise pins, route and effects are in
`.codex-artifacts/task320-scope-handover-field/operation-plan.md`.

Autonomous work remains technical execution, local fixture/path/tool corrections and narrow
review within scope. Only the consolidated target decision remains. User close/reopen help is
execution assistance, not renewed approval. Card creation does not grant external authority.

## Constraints and protection

- Protected: resource/meta bytes, old immutable Base/generations/readers, previous runtime
  releases, producer/epochs/receipts under product archival ownership, registration, historical
  STOP/failure evidence, other projects and unrelated dirty state. No force kill or deletion.
- No Recovery, Retry Service, Pause/Resume, registration Repair/Configure, reconnect, automatic
  Full, resource edits/add/move/delete, source behavior change, ZT or network action.
- Use normal Project Control UI controls; no field-only reflection/control implementation or
  patching of control/owner/status/active-generation records. Authoritative settings are data
  and may be changed exactly as described because no root-editing product UI exists.
- The proposed field envelope is one install, one Apply, one profile activation, one Full and
  <=7 query operations; first identity/ownership/product/tool anomaly closes that attempt.
  No retry/reconnect or automatic rollback. This is a proposed concrete attempt boundary,
  not a newly invented standing rule for local development or future stages.
- Freshness is excluded. An unavailable observation/gap alone is reported as evidence and
  does not justify Recovery or block otherwise coherent stored Base checks. Identity or current
  scope query errors remain functional failures. Product stop deadline is 30 seconds.
- Coder/Verifier do not launch Unity or reconnect unavailable MCP. Planner reports unavailable
  Unity interaction and requests assistance without substituting another lifecycle route.

## Acceptance Criteria

- [x] Concrete pinned candidate, supported installer wrapper and normal UI route prepared.
- [x] Wrapper syntax, pure data/path/backup helpers, atomic manifest fixture and candidate
  inventories pass local validation without target or process access.
- [ ] Independent narrow local review complete.
- [ ] Consolidated target authorization recorded before target access/effects.
- [ ] Exact target, package/runtime/source pins, idle ownership and empty controls admitted.
- [ ] Exact backup/install/readback; original immutable/protected state remains byte-stable.
- [ ] Native reviewed Apply records owned graceful stop, same old owner exit, exclusive leases,
  transaction/binding commit and normal readiness; no orphaned live process/operation.
- [ ] New config requires explicit profile/Full; old Base/producer/epoch remain managed and
  retained; one new Full publishes complete current scope coverage with unchanged resources.
- [ ] <=7 same-generation stored Base reads match input references; complete response evidence
  and independent narrow result review recorded. No freshness or ZT-scale inference.

## Gate Classification

- Functional hard gates: candidate/target identity, quiescent installation, verified backup,
  scope receipt/stop ownership/commit, current-config baseline requirement, old data retention,
  new Full complete coverage and coherent same-generation stored query facts.
- External prerequisites: consolidated authority; normal target close/reopen; available normal
  Unity interaction. Unavailable MCP stops that operation, not authorized local preparation.
- Evidence warnings: compiled/distribution evidence is reused from TASK-319; local wrapper
  tests do not establish installer execution or native Unity. Observation freshness and ZT
  scale are outside this task. TASK-318 r03 owner timeout remains unexplained.
- Functional verdict: LOCAL_PREPARATION_PASS, field NOT_RUN.
- Evidence status: local COMPLETE pending review, field DEFERRED pending authority.

## Verification / Result

`Validate-Local.ps1` parses wrapper/packaged installer and extracts only four pure helper
functions into task-owned fixtures. It never executes wrapper top-level/installer/process
guard. Eight checks PASS: containment, unsafe paths, file/tree backup, isolated manifest
delta, real atomic replace/backup, candidate inventories/pins, installer syntax, no force
delete and explicit native exit capture. Previous checks remain task-owned fixtures; no
target was used. Local checks are autonomous; there is no local run-count approval gate.

Local files: Install-ResdbTest.ps1, Validate-Local.ps1, local-validation.json,
operation-plan.md, conclusion.md and prep-freeze.json under the task evidence directory.
No product source, old candidate or prior evidence changed. Owned fixtures/backups/receipts
are retained with this task; no retirement/delete operation is included.

## Next

Stable preparation triggers independent read-only review. After a review PASS, Planner
presents the concrete consolidated target effects for a single user decision. If authorized,
execute the prepared route with fresh immutable field evidence; do not resume TASK-312 or
TASK-316 STOP attempts. Finish after the scoped evidence/review, without expanding into
freshness, scale or general architecture work.

## Planner local-preparation closure — 2026-11-11

**LOCAL_PREPARATION_AND_INDEPENDENT_REVIEW_PASS / FIELD_NOT_AUTHORIZED.**
Independent narrow review matched all 16 frozen files and candidate/installer pins,
reviewed the wrapper and normal product routes, and found no proven blocking defect.
The independent local-review acceptance item is complete. The original prep freeze
`dea60760703f10885b7ea44626f9236d42da9ca26d88b2d88886021a4c673bd6`
continues to identify the Coder snapshot before this append-only closure. No wrapper,
candidate or frozen evidence was changed after review. See task-local `review.md`.

Only the consolidated external-effects decision remains before target access and
execution. This task has not admitted or modified ResdbTest_0. Close/reopen assistance
within an approved sequence will not require a second authorization.

## Field authorization — 2026-11-11

The user answered "同意授权" to the complete consolidated TASK-320 proposal: one
backup/install of TASK-319 in ResdbTest_0, at most one normal close/reopen, roots
Assets -> Assets/ResdbSmoke and one product Apply, explicit Formal Base activation,
one Full with 120-second configured stop budget and at most seven stored Base UI
queries, retaining protected resources, old Base and history. The user subsequently
confirmed normal target Unity closure. This grants the proposed field effects only;
the stated attempt boundary and exclusions remain. Status: AUTHORIZED_IN_PROGRESS.

## Field attempt disposition — 2026-11-11

**STOP / UI_CAPTURE_TOOL_STOP_NOT_PRODUCT_VERDICT.** The one backup/install completed
(1,991 backup files, installer exit 0, TASK-319 runtime/package readback and old file
protection passed); independent installation-evidence review PASS. User normally
reopened Unity. Existing MCP instances/project/editor resource reads and Console
read confirmed the expected target, idle/ready and zero errors. Complete static
post-reopen protection admission remained incomplete.

The first computer-use window capture failed with `FrameArrived timed out: timed
out waiting on channel`. No input/retry/reconnect/substitution followed. Scope edits,
Apply, profile activation, Recovery, Full, Base queries and resource edits are all 0.
The installed candidate is retained, Unity remains product/user owned, no rollback
or process termination occurred. See task-local field-stop.json, field-conclusion.md
and installation-review.md. Preserve this stopped attempt; it cannot be resumed.
