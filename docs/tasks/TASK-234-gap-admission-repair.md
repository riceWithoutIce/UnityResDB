# TASK-234: Pre-recovery gap admission repair

## Status and execution

COMPLETE / LOCAL REPAIR AND INDEPENDENT REVIEW PASS — 2026-11-07.
Parent: TASK-233 admission STOP and TASK-232 wiring.
Execution mode: subagent; Coder resdb.coder.standard, then read-only Verifier
resdb.verifier.standard. Inherit main model/reasoning, no override. Sole writer
then stable focused review; no duplicate parent review.

## Goal and authorization inheritance

User said continue after the identified pre-recovery admission conflict. Existing
development authority covers local implementation/debugging/direct dependencies,
proportionate checks and review. Correct the local preparer so the confirmed
pre-Recovery state (producer observing, empty epoch, authenticated persistent
Service gap) can truthfully yield phase1 unavailable/observation_gap instead of
requiring it already be gap-free. Explicit Recovery and all later baseline/Full
gates stay strict. No live authority or unused quota from TASK-233 is inherited.

## Scope and protection

Primary new root `.codex-artifacts/task234-gap-admission-20261107/`, this card's
Result, and concrete unexecuted `docs/tasks/TASK-235-gap-recovery-live.md` if
needed for a complete handoff. Derive only necessary local preparation/gate/
staging/command/classifier-lineage wrappers from stable TASK-217 and TASK-232.
New future attempt `task235-attempt-a`, stable task217 `live-attempt-235/` and
`snapshots/task235/`; do not create those real future roots here. Necessary
offline control outputs may use an explicitly named local-control root inside
stable task217 containment. Preserve every historical source/pin/fixture/report,
TASK-233 STOP/raw diagnostic, installed consumer files and current processes.
No consumer reads/process probe, actual snapshot, observer/guard/collector/bridge,
Unity/Service/MCP, Recovery/Full/query, install/download/reset/deletion or VCS.

## Required behavior

- Use a derived local admission module, preserving stable original files and
  source pins. Maintain complete raw-record hashes/size/path/schema, canonical
  producer/head, old DB/manifest/coverage identity, installed/OS/heartbeat checks,
  observing empty epoch and other previously required prerequisites.
- Explicitly validate the captured current-epoch Service gap schema/bindings:
  actual immutable raw bytes, exact path/current producer+queue+editor identity,
  diagnostic chronology, Service process/start context and bounded values as
  supported by its actual schema. Cross-epoch/foreign/malformed/unbound or
  contradictory evidence refuses. Do not merely delete the old gap refusal,
  suppress diagnostics, relabel the epoch healthy or reuse an old snapshot.
  Current producer diagnostics/producer state gap and nonempty journals remain
  outside this narrow observed branch unless independently justified; do not
  generalize unsupported states to force a pass.
- Phase1 with admitted Service gap emits unavailable/observation_gap with null
  producer_session_id/producer_epoch/queue_epoch and null observed/applied fields,
  matching actual codec. Gap-free branch retains baseline_required with its
  existing fields. Both are checked by unchanged actual driver.gate_check.
  Post-Recovery phase2 must be baseline_required in a new epoch; phase3 needs
  full fresh chain. No new product tolerance, timing or automatic recovery.
- Gate generation must call the derived module for phase1, not silently return
  to old gap-rejecting stable derive. Correct all actual stage/phase command
  references and pins. Observer/guard remain exact TASK-231 reviewed bytes;
  parent shared inspection, active waiting, cooperative STOP/closure and strict
  actual RECOVERY_GATE_PASS classifier behavior are retained.
- Keep product queue.lock 250 ms and heartbeat five-second policies unchanged.
  Exact historical lock holder/cause is unresolved; this is acceptance-tool
  admission repair, not a product reliability fix or freshness claim.

## Acceptance and verification

Test actual new derive -> prepare -> phase1 entry against the sealed TASK-233
snapshot/raw files and its real immutable SQLite DB entirely offline. Do not
replace that core path with a fake-preparer seam. Actual historical snapshot is
a local regression input only, not current/fresh consumer admission. For a test
of the outer <=60s staging wrapper, build an explicitly synthetic repinned local
fixture or isolate clock; never alter sealed original timestamps/bytes or claim
them current. No real bridge/fake subprocess needed: unchanged driver gate_check
and template/proof equality checks are sufficient for this local change.

Add necessary direct refusals for raw/diagnostic tampering, wrong epoch/queue/
editor/service/time/path, unsupported producer/nonempty epoch; gap-free branch
regression; phase2 gap refusal and phase3 epoch/watermark requirements. Validate
generated stage/gate command wiring really uses the derived module and correct
future roots/pins, stale/occupied protection unchanged. Reuse adequate checks;
no old 19/38/47/driver suite rerun or broad audit. Preserve failures and apply
local corrections autonomously. Exact command/results and honest test boundaries
in Result, small source/content pins and resource ownership only.

## Completion

Coder appends stable Result, releases writer; read-only Verifier checks this
defect and necessary regressions, without duplicating adequate controls or
consumer access. Retained tools/fixtures/evidence owned by repository maintainer;
foreground checks/native handles/SQLite connections close, no persistent process.
If new operational card is prepared, same one Recovery/one Full120/single
connection/four calls/first anomaly/no retry envelope remains PROPOSED only.
Close local repair after PASS; further live decision names the actual new effect.

## Coder Result — 2026-11-07

STABLE / SELF-CHECK PASS; writer released for parent-managed read-only Verifier.
Derived core, narrow authenticated Service gap binding and exact pinned phase1
preflight/staging now produce truthful observation_gap/null fields. Historical
sources/pins and product timing remain unchanged; post-Recovery gates stay strict.
Actual sealed TASK-233 raw/real immutable SQLite -> derive -> prepare -> generated
phase1 passed. Final focused control run4:52/52 PASS; failed runs1–3 retained with
root causes/corrections. Full command/result/proof limits/resource ownership and
source pins: `.codex-artifacts/task234-gap-admission-20261107/coder-result.md`.
Concrete TASK-235 card is PROPOSED only; its real future roots remain absent.
No consumer read, process probe/start, live operation, install/deletion or VCS.
Product queue-lock latch cause remains an unresolved independent reliability issue.

## Independent Verifier Result — 2026-11-07

PASS, no blocking findings. Parent persists the returned read-only report without
duplicating the review. Verifier checked 21 content pins, 41 tool pins and 26
stable-source digests; the sealed baseline and 78 raw records matched their
digests and lengths. Gap admission binds identity, diagnostic and time boundaries;
the real generated phase1 correctly returns observation_gap with null epochs and
applied fields. Existing 52/52 controls and actual-entry evidence were reviewed,
not rerun. Strict phase2/phase3 gates, exact TASK-231 observer/guard and strict
classification remain. TASK-235 is a proposal only; future live roots are absent.
Verifier made no edits, consumer access or live operation. Main model/reasoning
inherited; actual backend metadata unavailable.

Functional verdict: PASS.
Evidence status: COMPLETE for this local tooling repair and focused review only.
No product reliability, freshness, consumer acceptance or release PASS is implied.
TASK-233 remains STOP; its quota is not reused. Product lock-holder/root cause
remains unresolved. Retained tooling, control fixtures and evidence are owned by
the repository maintainer; local checks ended with no persistent runtime resource.

Completed: local admission repair, proportionate controls and independent review.
Next actor: User, then Planner.
Next action: decide the new TASK-235 operational scope (one Recovery, one Full
with 120-second budget and one stdio connection with four fixed calls); this
completed local task supplies no new live authority.
