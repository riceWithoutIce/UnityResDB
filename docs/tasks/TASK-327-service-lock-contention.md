# TASK-327: Service observation lock contention

## Status

LOCAL IMPLEMENTATION AND INDEPENDENT REVIEW PASS. TASK-326 live admission remains STOP with zero Animation saves.

- Parent task / authorized stage: TASK-326 / E4 Animation maintenance capability.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: bounded Service capture classification with focused real-store controls and stable-result read-only review. Actual backend model and reasoning metadata are unavailable and are not assumed.

## Objective

Do not permanently claim observation loss solely because Service could not acquire the shared journal lock within its existing 250ms acquisition budget. A Windows sharing/lock violation from that acquisition makes the current observation unavailable; it never supplies cached fresh proof. Preserve the original five-second continuity lease, validation, mutation-window deadlines and irreversible same-epoch gap latch.

TASK-326's actual gap record identifies acquisition failure/HRESULT 0x80070020 with 265.9ms wait, not a five-second heartbeat timeout. Its historical lock holder is unknown. This repair addresses the confirmed classification path, not attribution or every source of contention.

## Scope

- Service `FormalBaseObservationStore.cs`, directly affected validation-harness controls/entry, this card and `.codex-artifacts/task327-service-lock-contention/`.
- Acquire-stage sharing/lock violations 32/33 only. Other I/O, permissions, identity, chain and publication failures remain fail closed.
- Protect Editor heartbeat/callback semantics, lock budget, ordinary five-second fence, input assets, installed consumers, current gap, old generations and TASK-325/326 evidence.
- Diagnostics have Service ownership, bounded first occurrence per observed epoch and existing generated-root retention; local controls own their isolated fixture trees and handles. Retained task evidence belongs to TASK-327 until explicit evidence retirement.

## Authorization envelope

- Source: current user instruction to continue the aligned E4 capability; necessary local debugging/direct correction within that objective and workflow.
- Permitted effects: implementation, isolated real Windows file-lock controls, proportional build, query proof controls and independent narrow review.
- No consumer access, Unity/MCP, installation, release publishing, Recovery, Full, restart or live attempt under this card. Existing TASK-326 STOP remains closed. These excluded effects are not required for local correction and are not silently granted by a new task ID.
- No user interaction is required for local work. Escalate only genuinely missing decisions or new important external effects.

## Constraints

- Busy acquisition yields unavailable/Online=false, does not renew lastAdvance/heartbeat or clear a gap. An existing gap remains observation_gap. Cold/starting capture cannot establish online/fresh.
- If the established ordinary lease is over five seconds, contention still latches gap; subsequent newer heartbeat cannot renew the stale epoch. An already admitted still-timely mutation window retains only its original bounded exception and never creates fresh proof while busy.
- A successful later acquisition revalidates the entire producer/head/chain/process/epoch/applied binding.
- Query before/after observation must reject require_fresh when either capture is busy.
- Coder is sole writer until stable Result; Verifier is read-only. Native model/reasoning inheritance used, unavailable actual metadata disclosed.
- SDK use runs through existing environment ownership helper, disables persistent tool PATH registration, compares User/Machine environment and restores process settings. No package download or broad test by default.

## Non-goals

Editor callback retry/queuing, shorter lock holds, performance guarantees, actual historical holder identification, automatic gap recovery and Animation field acceptance.

## Acceptance Criteria

- [x] Actual Windows exclusive queue lock lasting beyond 250ms but within the original lease returns unavailable without a gap; release plus full valid reread can become online again.
- [x] Persistent contention past five seconds and other existing correctness failures latch gap; release/new heartbeat cannot clear it.
- [x] No stale fresh query proof before/after contention; cancellation and exact error classification remain intact.
- [x] Scoped controls and compilation pass; stable source/evidence pins and ownership are ready for independent read-only review.

## Gate Classification

- Functional hard gates: no false fresh, no lease renewal/old-gap clearing, exact acquisition classification and preserved validations.
- External scope: local controls only; live Animation and any installation remain separate.
- Functional verdict: PASS for the bounded local Service acquisition correction.
- Evidence status: WARNING — no installed candidate or live reacceptance; historical lock holder remains unknown.

## Verification

Use existing Service validation harness with actual `FormalBaseObservationStore` and journal Windows file locks. Reuse affected diagnostic/fresh-query controls and add only focused cases for this boundary. Run proportional compilation with local cached dependencies; record exact commands/results. Preserve failures and fix within this task rather than weakening tests. No complete repository or Unity suite.

## Result

2026-11-12 Coder local PASS. Native model/reasoning inheritance was used; exact backend model/reasoning metadata are unavailable and are not asserted.

Changed the Service capture only for acquisition-stage native HRESULT sharing/lock violations 32/33, before the lock was acquired. Busy returns `unavailable/producer_unavailable`, Online=false, without changing heartbeat, lastAdvance or gap. Existing gaps remain rejected. An established ordinary lease over five seconds still latches `journal_lock_lease_expired`; a subsequently advanced heartbeat cannot clear it. An already admitted timely mutation window keeps only its original deadline and still supplies no busy fresh proof. The 250ms lock budget, five-second fence, Editor callback/heartbeat and full validation paths are unchanged.

One first-contention diagnostic is retained per observed epoch (plus an `unknown` cold record if needed) under Service-owned generated state, separately from immutable first-gap diagnostics. Service owns these alongside the epoch's other diagnostics until explicit generated-state/epoch retirement; no independent daemon, lease or cleanup owner was added. Diagnostic write failure cannot make a result fresh, clear a gap or replace the observation result. Repeated contention does not overwrite or append records.

Added the validation-only `focused-task327-lock-contention` entry and production-Store/Journal controls. Adjusted the old diagnostic test that incorrectly required a gap after any 250ms held lock: it now verifies temporary unavailable first, and still verifies a real gap when the original lease is expired. A task-owned runner uses existing validation workspace/environment ownership helpers, cached packages and an explicit offline restore source; no SDK registration, tool installation or network feed was used.

Actual results: **33/33 TASK-327 controls PASS**, including real exclusive Windows locks, a held lock spanning more than five actual seconds, no lease renewal, cold/starting, first diagnostic retention, release/full reread, corruption after release, other acquisition error, cancellation, original admitted-window exception, and actual observed-query before/after busy refusal. Query controls construct a real complete empty SQLite publication; only the healthy observation half is injected, while the busy half comes from real Store capture. A positive fresh query proves the fixture can otherwise return fresh. **92/92 affected observation diagnostic controls PASS**. Required harness/dependency build: exit 0, zero warnings/errors. These are generated local controls, not Unity callback evidence. HRESULT 32 was exercised as a real native sharing violation; the exact HRESULT 33 branch shares the bounded classification but was not separately forced as a native OS lock violation.

First local run failed before controls because the task runner incorrectly requested `--no-dependencies` in a new owned build tree. Its four missing-reference compiler errors and cleanup result are retained. Correcting that task-only flag led to the successful second local run (44.547s total). The product source did not change between those runs. Both owned validation runs were removed by the existing ownership manager; task-owned exported fixture evidence/logs remain. Compiler/shared MSBuild node reuse was disabled; all SDK/harness child invocations exited. Process environment was restored and User/Machine persistent environment compared by the existing guarded SDK entry.

Changed product/harness files: `FormalBaseObservationStore.cs`, `Task189ObservationDiagnosticsControls.cs`, `Task327LockContentionControls.cs`, and the validation-only branch in `Program.cs`. No Editor source, consumer, distribution, release, registration, input or historical TASK-325/326 evidence changed. TASK-327 owns retained local tools, source snapshot and 77 exported fixture files (315770 bytes) until explicit evidence retirement. The shared validation cache retains its existing owner; no new orphan workspace remains.

The original TASK-326 gap remains latched and was not repaired in place. This result does not identify its holder, establish native Animation success, solve Editor lock contention or prove a performance improvement. Stable manifest/result and exact command are in `.codex-artifacts/task327-service-lock-contention/`.

## Next

- Actor: Planner.
- Action: prepare/review the paired offline TASK-328 candidate. No installation, consumer access or new live attempt is implied by this local correction.

## Independent closure

Read-only narrow Verifier PASS, no blocking findings, bound to stable manifest `eca0eb009cc913073d2b3b0312d344b33c0cb711177f03dfb75e560496feb0a3`. All 98 stable files and 10 working source hashes match; retained 33/33 + 92/92 results, build and owned-run closure were checked without rerunning tests or accessing a target. See [review](../../.codex-artifacts/task327-service-lock-contention/review.md). Actual backend model/reasoning metadata unavailable; native inheritance used. Native HRESULT 33, installation, Editor contention and Animation field limits remain explicit.
