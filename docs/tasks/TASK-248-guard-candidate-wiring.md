# TASK-248: Wire the repaired guard candidate

## Status

DONE

- Parent task / authorized stage: TASK-247 completed offline diagnostic repair; user continued.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at each dispatch
- Selection reason: this is a narrow cross-bundle pin and launch wiring change involving native diagnostics and failure closure. Registered model gpt-6.1-sol.

## Objective

Integrate the TASK-247 repaired guard into the TASK-244 successor preparation
bundle without changing observer, driver, collector, timeout, share or STOP
semantics. Ensure generated launch commands and manifests use the repaired guard
and all of its candidate-local dependencies, then rehearse the wiring offline.

## Scope and authorization envelope

- User continuation authorizes local implementation, pin/path corrections,
  synthetic rehearsal, direct regression repair and independent review.
- Primary output: new `.codex-artifacts/task248-guard-candidate-wiring/` bundle,
  task card and any proposed-card update needed to describe the candidate.
- Read-only inputs: frozen TASK-243/TASK-244 bundles, TASK-247 candidate and
  verifier result, TASK-245 proposal/STOP closeout. Historical attempts and old
  cards remain immutable.
- No target reads/process lookup, Unity/MCP/Service operation, installation,
  connection, Recovery, Full, query or live retry. Unity stays closed.
- Existing unrelated dirty state and product source are protected. No deletion,
  cleanup, commit or publication.

## Constraints

- Coder sole writer, then independent read-only Verifier. Use fresh rehearsal
  roots; do not alter TASK-244/247 frozen evidence or reuse occupied output.
- Pin TASK-247 guard, publication lock, native reader and diagnostics plus direct
  transitive imports. Do not silently mix TASK-244 old guard with TASK-247 files.
- Preserve native share flags 7, missing 2/3 pending behavior, 250ms acquisition
  policy, structured STOP/secondary diagnostics and first-terminal latch.
- Generated guard argv must use absolute Python and the new candidate path;
  attempt-root and publication lock containment must remain enforced. Any stale
  path, pin drift, pre-started/armed root or missing dependency fails closed.
- Local fake/fixture resources are owned and closed. Results distinguish synthetic
  wiring from field evidence; no new live card or authority is created here.

## Non-goals

- New live attempt, target admission, Unity restart, contention policy changes,
  product repair, freshness/release acceptance or historical cause attribution.

## Acceptance Criteria

- [x] Fresh offline preparation emits the repaired TASK-247 guard and complete
  candidate-local dependency pins; no legacy guard path remains in relevant argv.
- [x] Focused controls reject stale/mixed pins, wrong roots and missing guard
  dependencies, while preserving TASK-244 phase/authority wiring.
- [x] Repaired guard diagnostics and 16/16 TASK-247 regression evidence remain
  bound to the exact candidate hash; no broad suite is needed.
- [x] Python/PowerShell syntax/compile checks pass and all owned local resources
  close; original TASK-245 STOP evidence remains unchanged.
- [x] Independent Verifier passes the stable wiring result.

## Gate Classification

- Functional hard gates: exact repaired-guard pin/argv binding, fail-closed root
  and dependency validation, preserved diagnostic behavior.
- External prerequisite: none for local work; no live effect is authorized.
- Evidence warning: offline wiring does not prove target admission or freshness.
- Functional verdict: PASS
- Evidence status: COMPLETE for SYNTHETIC_WIRING_ONLY scope

## Verification

Run the actual successor preparation/configuration entry on synthetic sealed input
and focused negative wiring controls. Use fresh output roots and preserve failed
iterations. Compile only affected Python/PowerShell sources; do not rerun full
field acceptance or access Unity.

## Result

Stable Coder Result: `.codex-artifacts/task248-guard-candidate-wiring/RESULT.md`.
Final synthetic actual staging/configuration rehearsal
`rehearsals/1794191064836774500/results.json`: 16/16 focused wiring checks PASS.
Candidate-local four runtime files are byte-identical to TASK-247; exact original
independent 16/16 result and hashes are bound in `task247-evidence-binding.json`.
Absolute Python/path/argv, complete dependencies and direct-child numeric roots
pass; stale/mixed/missing pins, wrong/occupied root, missing dependency and
prestarted/prearmed controls fail closed. Phase/authority and guard semantics
remain unchanged. Python 12-file compile and three PowerShell parse checks PASS.
PowerShell target-reading adapters are syntax checked only, never executed.
All owned local resources closed; no target/live effect or new live authority.
Coder `resdb.coder.deep`, reasoning/model inherited without override; backend
metadata unavailable. Sources stable; writer released. Independent Verifier pending.

## Next

- Actor: Planner / User
- Action: offline wiring complete; keep Unity closed until a concrete fresh field plan and applicable authority cover reopening/admission. TASK-245 remains stopped; this task starts no live attempt.

## Independent Verifier Verdict

**PASS; no blocking findings.** Profile `resdb.verifier.deep`, registered model
`gpt-6.1-sol`, reasoning inherited without override. Exact backend metadata
unavailable to the role, not inferred.

- All 28 stable-coder snapshot entries matched. Candidate-local argv, complete
  pinned imports, four exact TASK-247 runtime files and original independent
  TASK-24716/16 results/closure binding passed; no old guard module mixing.
- Independent command:
  `python .codex-artifacts/task248-guard-candidate-wiring/check_wiring.py`.
  Fresh `rehearsals/1794191200292580100/results.json`: **16/16 PASS**.
  Emitted commands:
  `live-attempt-1794191200301056600/launch-commands.json` (synthetic only).
- Verified actual stage/configure, absolute interpreter/argv, three-phase
  layout, contained publication lock and offline authority refusal. Wrong or
  occupied roots, bad seal, mixed/stale/missing pins, each missing guard runtime,
  prestarted and prearmed state fail closed. Actual local Guard imports its
  three local dependencies and returns WAITING for synthetic missing evidence.
- Independent memory compilation of 12 Python files passed. Three PowerShell
  files parsed with zero errors via Parser::ParseFile; none of the target-reading
  scripts were executed. The preparer's imported gate_check and emitted local
  driver's corresponding implementation match for this integration scope.
- Evidence is SYNTHETIC_WIRING_ONLY: target_accesses=0, helper_launches=0,
  resources_closed=true. No target/process/Unity/MCP or live effect, source/card/
  historical mutation. Only new Verifier-owned output was written. TASK-245
  remains nonresumable STOP. Unity closed is the user's last reported state,
  not a new process inspection. No freshness or field-admission claim.

Planner accepted the scoped verdict and closed TASK-248. Repository maintainer
owns retained candidate, rehearsal and failure evidence until superseded under
scoped retirement; no unresolved owned live resource remains.
