# TASK-304: Material mutation window field gate

## Status

PREPARATION_LOCAL_PASS / LIVE_NOT_STARTED. Parent: TASK-303 local candidate and
independent review PASS. TASK-301 remains stopped; its changed Material, original
failure and old generation are preserved. TASK-304 is a new prospective attempt,
not continuation of TASK-301.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep; Verifier: resdb.verifier.deep
- Reasoning: inherit main session at dispatch; no separate override.
- Selection reason: reuse the reviewed installer and prepare bounded cross-process
  mutation/admission/query wiring, followed by stable artifact-only narrow review.
- Planner alone performs any separately authorized field effects through the
  user's already-open Unity MCP. Neither role starts or reconnects Unity/MCP.

## Objective

Install the coherent TASK-303 candidate and prove one existing Material edit/save
reaches the real Unity callback, durable observation, automatic maintenance and
new complete generation. Prove Service admission before mutation, correct
freshness and retained old generations. Saving alone is not success.

## Scope and protection

Target only `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, Unity 2022.3.62f3,
Formal Base, roots `Assets`, empty excludes, Material/Animation. Re-admit actual
identities; no historical process/epoch/generation pin is current evidence.

Candidate: `dist/0.3.0-preview.1-task303-mutation-adapter-final/`; release.json
SHA256 `58b348ba317388923ad899d6c7fe3cd693b287605d65498d7f9c53155704035b`.
No rebuild or replacement candidate is part of this gate.

Only `Assets/ResdbSmoke/SmokeMaterial.mat`, property `_SampleValue`, may change
once. Read actual GUID, clean loaded value and source hash immediately before
arming. Choose one finite, different float32 value; never assume the historical
0.75 or roll back TASK-301's edit. No asset additions, moves or deletions. Protect
Animation/Shader/texture and all `.meta` identities, config/scope/profile and
registration. No Repair, Retry Service or config fallback. Preserve all prior
Base generations, runtimes, release candidates and historical evidence.

## Authorization envelope

The user's continuation after the proposed candidate-install/Material next step
advances preparation and review autonomously. Ordinary implementation, fixes and
proportionate local checks remain covered; this card adds no approval stage of
its own. TASK-302/303 were local-only and TASK-301's one attempt stopped.

The genuinely additional effects are any necessary recovery of the latched gap
and one Full to establish a fresh baseline; these were excluded from the prior
Material narrow slice. Planner must obtain the user's decision on these concrete
effects before submitting them. Do not infer new Recovery/Full authority from a
new task number or silently reuse a stopped attempt. Confirm the final field
envelope together, not step-by-step. User close/reopen assistance after that is
an interaction, not another approval. Readiness/preparation alone creates no
consumer installation, resource change, query connection or real attempt.

## Proposed field sequence and budgets

These are the concrete proposed operational bounds for the new attempt; local
development estimates are not user hard limits. Freeze them with the actual
field decision. No unlimited live retries are inferred.

1. Read-only initial admission: exact target, existing user-open MCP, ready/idle
   Editor, zero relevant errors, current binding/profile/scope, generation,
   pending requests/claims, actual processes and candidate. If Unity/MCP is
   unavailable, request the user's assistance; do not launch or reconnect it.
2. At most one normal user close/reopen cycle and one backup/install. Use the
   task-local reviewed-entry wrapper: quiescent target, no pending controls,
   sealed candidate and task-tool pins, fresh backup under TASK-304 attempts,
   formal packaged runtime installer, exact runtime/ownership/launcher checks,
   then the single UPM dependency value switch. No other manifest semantics may
   change. Keep old runtime and Base bytes. Re-admit after reopen; only an
   attributable package-lock update for this reference is expected from Unity.
3. If needed and covered by the user's new decision, submit at most one explicit
   recovery, wait for its exact terminal success/new observing epoch, then one
   Full with configured stop budget 120 seconds to create a fresh baseline.
   Healthy, already applied state can skip these actions. No hidden automatic
   recovery or extra Full. A failure stops this attempt.
4. After the baseline is stable, seal actual Material/source/process/epoch
   inputs and the baseline generation. Open one owned direct-stdio bridge and
   execute `resdb_status`, then `res_get_base(require_fresh=true)` for Material.
   The independent immutable SQLite/file oracle supplies expected generation,
   coverage, source identity and full freshness fields. This is direct protocol
   evidence, not registered-AI namespace evidence.
5. In ONE awaited orchestration cell: execute the compact generated arm through
   Unity MCP; parse/save the complete structured arm; externally poll its exact
   Service admission for at most 20 seconds within the product's 30-second
   window; immediately execute the generated exact native Material adapter once.
   There is no LLM turn between arm, admission and mutation. No Unity-main-thread
   wait, listener, window renewal, retry, second edit or global SaveAssets.
6. Observe owned durable files outside Unity until the target callback and one
   automatic-maintenance successor are terminal, normally within 120 seconds
   (Planner may budget up to 180 seconds before the attempt begins). Unexpected
   error, gap, foreign callback, failed action or identity drift stops immediately;
   a pending file alone is a wait condition, never permission for another tool
   call or mutation. Build the phase-2 oracle once publication is terminal.
7. On the same stdio connection, execute `resdb_status`, then the same Material
   get with require_fresh=true: exactly four ResDB tool calls total. Require new
   generation/source hash, correct applied receipt/watermarks, unchanged Material
   semantics except source/build identity, complete 2/2 coverage and old-generation
   hashes retained. Close the owned bridge with stdin EOF and verify exit.

Metadata/Console/read-only Unity operational calls are distinct from those four
ResDB queries and use a finite preparation-specific plan, not an artificial
per-read approval gate. RPC timeout is 30 seconds; gate wait defaults to 600
seconds for orchestration overhead, outside Unity. Product five-second continuity
fences and maximum 30-second mutation window remain unchanged.

At first anomaly stop the attempt: no extra query, rearm, recovery, Full, edit,
retry or reconnect. Preserve complete original failure and partial effects; never
claim fresh from stale Base availability. No source-fix/live-retry loop is granted
by this proposed single attempt.

## Prepared tools and ownership

Root: `.codex-artifacts/task304-material-window-live/`; tools and exact commands
are in `operator-notes.md`. `tool-pins.json` binds task-local helpers/runtime host;
`preparation-manifest.json` additionally binds this card and stable preparation.
The original 18-file preparation freeze/report is retained under
`revision-initial/`. Its independent review identified two preparation gaps;
the repaired helpers below close them without changing the product candidate.

`protection.py` captures every test Assets file, complete `.meta` bytes and the
fixed package/runtime/settings/config/profile/registration files at the healthy
baseline. `snapshot.py` compares that set after mutation, permitting only the
chosen Material source bytes; it also compares unchanged resource identities,
including Animation source/type/path/GUID/strategy/schema. Installation separately
backs up and protects `.codex/config.toml`.

`orchestrate.js` is the actual single-cell arm/admission/mutate entry, using
`orchestration_io.py` for sealed inputs, raw response retention, pending-only
admission, terminal waiting and closure. `wait_terminal.py` watches failure,
gap/identity/foreign-callback/cancel/timeout and publishes phase 2 only after the
complete snapshot passes. Any caller/query error propagates STOP to the same
single query driver, which owns EOF/forced-handle closure. It then joins that
driver's exit evidence. `control_payloads.py` generates the actual current
candidate Recovery and Full (`ProjectWindow.Enqueue`, 120000 ms) payloads, compiled
offline alongside inspect/arm/mutate. Current identities and values remain
runtime inputs; timing-sensitive caller logic is executable, not an unwritten
operator step.

The formal installer owns installed runtime payload/ownership and launcher;
TASK-304 owns backups and evidence until the replacement acceptance is complete.
Old installed releases retain their existing owner/retention, with no deletion.
Planner owns the single stdio child, its streams and bounded waiting: EOF on
normal/failure/cancel, wait ten seconds, forcibly close only the original owned
child handle if necessary and record cleanup separately. No foreign PID killing.
No product background poll/listener or Unity subscription is created. All local
synthetic subprocesses exit, and retained fixtures/compile outputs have TASK-304
as owner until supersession; they may then be reclaimed without historical
evidence or consumer-state cleanup.

## Acceptance and evidence

- Local preparation: candidate binding, isolated installer preconditions,
  exact switch/protection, actual admission validation, compiled reflection
  payloads, immutable SQLite baseline/callback/parent/old-retention oracle and
  fixed-four-call protocol/first-error/EOF cleanup controls PASS.
- Live: exact current admission; Service-admitted one-use window; target-only
  native save; exact imported callback with no move/delete; completed action;
  consumed window/admission; same-epoch head/applied/parent/successor chain;
  complete source/meta inventory and no orphan expected-resource rows; correct
  four query responses; protected state and old-generation retention; owned exit.
- Warnings: this narrow clean-project Material gate does not establish Animation
  mutation, add/move/delete, ZT scale, all resource types, performance or release.

## Result

Preparation only. Coder used native model/reasoning inheritance; exact backend
model/effort metadata is unavailable in the child tool and is not asserted.
TASK-303 product checks/candidate build were not repeated. The preparation added
task-local tools/card only, with no consumer/Unity/MCP access or real installation.
See `preparation-result.json` for frozen control/compile evidence and hashes.
The initial generated arm fixture exposed a GUID-placeholder/API-name collision;
the renderer was corrected, native snippets compiled successfully, and the
original fixture is retained. This was an in-scope local correction.

The initial independent review required full final protection and executable
orchestration/terminal controls. Both are repaired in the same scope; focused
checks and the repaired source freeze are recorded in `preparation-result.json`.
The first JS harness used CommonJS require on a top-level-await cell and stopped;
that failure is retained and the harness now compiles the full cell through an
async vm wrapper. No real candidate or consumer was involved.

Repaired local checks: 49 focused Python assertions PASS, including full-byte
drift rejection and an actual fake single-connection terminal-failure/EOF path;
33 bounded installer-entry controls PASS, including registration backup/drift;
6 injected-tool controls of the actual complete JS cell PASS. All five generated
C# payloads compile against the installed Unity references with exit 0, zero
errors and one CS0219 unused-local warning in the Full-only wrapper. This warning
does not affect the reflection call. No TASK-303 product suite was rerun.

Functional verdict: PASS for local preparation only; evidence COMPLETE for that
class. Live verdict: NOT_STARTED. Stable preparation proceeds to declared narrow
read-only Verifier review, then Planner asks only the genuinely uncovered field
effects and carries already granted authority forward.
