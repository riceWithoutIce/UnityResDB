# TASK-209: Recovery reader safety

## Status

AUTHORIZED / IMPLEMENTATION — 2026-11-06. Parent task: TASK-208. User agreed to product recovery repair first, observer canonical-path repair second, with local implementation/isolated validation and independent review only. No consumer installation or new live attempt.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each dispatch; disclose unavailable actual backend metadata.
- Selection reason: shared Editor/Service recovery I/O boundary with narrow concurrency and lifecycle controls.

## Objective

The retained TASK-208 post-closeout log proves Service exited1 when Recovery.ServiceStep read producer.json after editor-result and encountered sharing violation0x80070020. Repair that concurrency/failure boundary using existing journal/ownership primitives, so a recoverable producer-read contention cannot escape and kill Service or be reported as successful recovery/freshness. Historical conflicting handle remains unidentified.

## Scope

- `Editor/Watch/UnityResDBFormalObservationRecovery.cs`, and only necessary direct changes in `UnityResDBFormalObservationJournal.cs`.
- One focused Harness-only `Task209RecoveryReaderControls.cs` in project-service-poc, plus minimal Harness-only Program selector; existing Task189ObservationRecoveryControls may be adjusted only for directly necessary regression wiring.
- Necessary small contract clarification for existing outcome semantics, this card, and `.codex-artifacts/task209-recovery-reader-safety-20261106/` for generated targets, runner, source snapshots and receipts.
- Reuse prior `.codex-artifacts/task204-observation-presence-race-20261105/` SDK runner, local caches and existing production/Harness graphs. Product sources already dirty/untracked are preserved and compared to a fresh task-start source snapshot, not HEAD.

## Constraints

- Local only: no real project reads/writes, Unity/Service launch outside generated Harness targets, MCP/IPC consumer connection, recovery/Full UI, install/candidate publish/download, dependency change, Git mutations, historical evidence rewrite or broad cleanup.
- Reuse journal locking with explicit lock ordering and release; do not recursively acquire a non-reentrant lock or hold it across a callback that reacquires it. Keep recovery serialization, command/owner binding, 30-second budget, five-second observation lapse, gap latch, immutable records and new-epoch requirement.
- Narrow producer sharing/lock contention handling only. Do not blanket-catch corruption/identity/programming errors, hide all IOException, retry indefinitely, auto-recover/restart/Full, serve cached/stale success or weaken freshness gates. Prefer existing result vocabulary (`new_producer_unavailable` / existing timeout) for an attributable terminal failure. If a new schema/outcome or broader host behavior is essential, return the concrete decision before implementing it.
- If terminal receipt cannot be persisted, preserve initiating error and actionable ownership; do not report success or ignore unfinished cleanup. No general recovery framework is required.
- Coder exclusive writer, then independent read-only Verifier. Parent relays stable results without duplicate tests/review. Do not query AIServer/Wiki.

## Acceptance Criteria

- [ ] Producer reads in recovery coordinate with actual heartbeat/replacement through existing synchronization; local control distinguishes old faulty behavior and corrected boundary where feasible. Real File.Replace evidence is distinguished from deterministic injected scheduling/held-handle evidence.
- [ ] A real held incompatible producer handle and journal-lock contention cannot silently complete recovery or kill the Service control loop; operation remains bounded and terminates or exposes the existing failure/timeout semantics. Validate before and after editor commit as affected.
- [ ] No duplicate commit, automatic Full/new recovery or stale/grant/owner acceptance. Incompatible/malformed state still fails closed; successful recovery still ends baseline_required, never fresh.
- [ ] Focused real shared-implementation controls plus existing recovery suite pass; production and Harness builds independently pass and production excludes Harness types/hooks.
- [ ] All owned handles/tasks/processes joined/disposed; original failures retained, stable source/build/test hashes and exact commands available for review.

## Verification

- Exact entry: new Harness selector `focused-task209-recovery-reader` and existing `focused-task189-observation-recovery`, using generated repo-owned targets and production worker graph when required. Production-library/host and Harness build use existing toolchain environment guard before any SDK probe and no restore/network unless already available local cache suffices.
- Coder records exact guarded runner command in result. SDK `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before version probe; verify User/Machine environment unchanged and restore process settings via existing helper.
- Natural contention reproduction at most two configurations, at most10seconds each. Deterministic scheduling/held-handle controls must be labeled accurately. Routine self-check correction allowance20minutes cumulative, under10minutes/check; preserve failed receipts, no unrelated suites/full regression.
- Verifier reads stable snapshot/pins, real entry control evidence and affected invariants; no duplicate rerun unless justified by a concrete evidence gap.

## Gate Classification

- Functional hard gates: Service escape at the repaired boundary, false success/freshness, identity/receipt/lock-order regression, failed affected controls or resource orphan.
- Evidence limitation: local concurrency/control results do not establish exact historical conflicting process, Unity behavior, successful distribution or consumer freshness.
- Functional verdict / Evidence status: pending.

## Ownership

TASK209 owns generated fixtures/builds/logs until explicit maintainer evidence retirement. Coder joins owned children/threads and closes handles on all exits; record exact failed reclamation and responsible next action. Existing consumer resources and old evidence remain under their existing owners and untouched.

## Result and next

Coder result: Functional verdict PASS for the repaired local boundary; Evidence status COMPLETE for named local controls, WARNING for historical causality and consumer acceptance. Changed product source is limited to `UnityResDBFormalObservationRecovery.cs`; the journal source was not changed. A Harness-only selector and `Task209RecoveryReaderControls.cs` were added. The 32 held-handle checks, existing observation31, recovery119 with three ordinary production workers, and independent production library/Harness/host builds passed. Initial compile, missing production-host regression, and corrected host regression remain retained. The first SDK invocation printed development-certificate setup; later guarded runners disabled certificate generation, and persistent environment checks passed. No certificate removal or claim of complete certificate-store restoration was made.

Independent Verifier result: PASS, no blocking finding. Nine pinned source/script/build hashes matched; lock ordering, narrow Win3232/33 handling, fail-closed non-contention errors, terminal AggregateException preservation, no stale success/freshness and production/Harness exclusion all matched the card. Verifier did not rerun tests or access consumer/Unity/IPC/MCP; actual backend model/reasoning metadata unavailable. Complete details: `.codex-artifacts/task209-recovery-reader-safety-20261106/result.md` and `verification.json`.

Next: separately implement and review the observer Windows canonical-path fix locally. No installation or live attempt is authorized by this task result.
