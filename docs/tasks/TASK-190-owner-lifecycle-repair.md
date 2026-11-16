# TASK-190: Service owner lifecycle repair

## Status

DONE — local implementation and independent focused verification PASS; Unity/live/release acceptance excluded.

- Parent task: `TASK-189`
- Authorization: user requested workflow ownership/retirement clarification and continuation of the aligned local owner repair, 2026-11-05. Prior live attempt remains STOP.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Model: registered `gpt-6.1-sol` for both roles.
- Reasoning: inherit main session at each dispatch; disclose unavailable actual value.
- Selection reason: bounded owner classification repair with existing lease authority.

## Objective

Prevent a historical stopped owner or provably stale active process identity from blocking normal Service startup. Preserve fail-closed behavior for malformed, foreign or uncertain ownership and preserve OS file-lease authority. Real startup failed because a stopped owner's PID had been reused by an unrelated process; no association to or termination of that process is permitted.

## Scope

- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectServiceSupervisor.cs`: owner observation only, plus minimal test seam if necessary.
- Focused owner tests in `Packages/com.rice.unity-resdb/Tests/Editor/ProjectRuntimeAndMcpRegistrationTests.cs` or one new focused test file and its required `.meta`.
- `docs/contracts/project-service-lifecycle-v1.md`: concise clarification only if necessary; no new compatibility policy.
- `ProjectServiceLease.cs` only if an evidenced direct defect requires it; its current exclusive acquisition, prior-owner evidence and stopped-before-release semantics should be reused.
- Local generated harness, snapshots and reports under `.codex-artifacts/task190-owner-lifecycle-20261105/`.
- Planner's workflow clarification is already in `docs/workflows/lightweight-development-workflow-v1.md`; preserve it.

## Constraints

- Snapshot allowed existing source/test/contract bytes before editing. Preserve all unrelated dirty edits and historical evidence; do not repeat broad git status/diff/history.
- Fully validate owner structure and project/instance identity before accepting `stopped` as no active execution owner. Active missing/exited process or proven start-time mismatch is stale; inaccessible or otherwise unknown identity remains uncertain.
- Observation is read-only: no deleting/rewriting descriptors, killing processes or resetting generated state. Absent observation is not proof that the lease is free. Only a successor holding the actual exclusive lease may replace its own compatible owner descriptor.
- Retain stopped/stale descriptor as prior-owner evidence until successor takeover; its manager is the existing project lease lifecycle. Lock file existence is not an active lock. Test resources have explicit local owner, disposal and reclamation paths; evidence is retained for this task's review rather than silently deleted. Cleanup failures must be actionable and preserve the initiating failure.
- Coder is exclusive writer, then a separate read-only Verifier reviews the stable snapshot. Parent does not inspect changing implementation or repeat stable tests.
- No real ZT reads/installation/cleanup, distribution build, Unity launch/restart, live MCP, Full, observation recovery, commit/push, AIServer or Wiki queries. Existing TASK-189 live evidence and STOP are immutable.
- SDK invocation forces `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before even a version probe, uses process-scoped settings and owned caches, restores original process variables, and verifies persistent User/Machine environment preservation.

## Non-goals

General recovery/compatibility controllers, whole-Library cleanup, automatic reset, heartbeat/freshness redesign, live acceptance or release claims.

## Acceptance Criteria

- [x] Valid stopped descriptor is absent regardless of historical PID reuse; no process inspection is necessary for that historical identity.
- [x] Active missing/exited or start-time-mismatched owner is absent; valid current runtime identity stays active.
- [x] Wrong executable, inaccessible/unknown process identity, malformed descriptor and foreign project/instance remain uncertain with diagnostics.
- [x] Observation leaves descriptor bytes unchanged. Actual lease contention still prevents a second owner and any descriptor overwrite, including stopped-before-lock-release tail; a free compatible lease can take over while retaining prior-owner evidence.
- [x] Focused controls execute the actual production observation path and actual lease acquisition/disposal. Helper-only assertions or text matching do not substitute.
- [x] Stable source/evidence pins and Coder Result admit independent read-only verification; all resources are disposed/reclaimed or explicitly retained under task ownership.

## Gate Classification

- Functional hard gates: owner classification, fail-closed unknown identities, descriptor preservation, exclusive lease/no overwrite, focused actual-path controls.
- External prerequisites and scope: no real-project operation authorized by this card.
- Evidence warnings: local stub compilation cannot establish Unity compilation/startup or live freshness.
- Functional verdict: PASS (stable B local controls and independent focused recheck).
- Evidence status: WARNING (see Coder Result limitations and SDK side effect).

## Verification

- Exact focused entry: create and run `.codex-artifacts/task190-owner-lifecycle-20261105/Run-OwnerLifecycleChecks.ps1` (may wrap a local .NET/generated harness); record exact arguments, compiled production sources and runtime dependencies in Result.
- Compile the actual owner observation path using minimal Unity stubs if needed; exercise actual `ProjectServiceLease` with owned generated fixtures. Persistent focused Editor tests should cover the same production behavior where practical.
- Expected <=10 minutes per check; cumulative local implementation/self-check allowance 30 minutes. Routine fixture/build/direct regression corrections and affected rechecks allowed within allowance, preserving original errors. Notify and stop further checks if an individual check exceeds 10 minutes or the allowance is exhausted.
- Adjacent regression: existing directly relevant owner/lease controls only; no full regression. Verifier reviews source, test fidelity, results and stable pins; no Unity or repeated execution unless evidence needs a specifically justified focused check.
- Review admission: Coder stable Result, required functional controls passed, exact changed-file list and source/evidence hashes, resource closure disclosed. Unresolved functional failures return to Planner rather than being waived.

## Result

### Coder stable result — 2026-11-05

- Functional verdict: PASS (bounded local controls).
- Evidence status: WARNING (production method extraction; Unity/live acceptance not run; SDK first-run side effect below).
- Execution: sole Coder subagent, declared profile `resdb.coder.standard`, registered model `gpt-6.1-sol`; the runtime does not expose a verifiable actual model identifier or inherited reasoning value, so these actual values are unavailable rather than inferred.
- Changed tracked paths: `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectServiceSupervisor.cs`; new `Packages/com.rice.unity-resdb/Tests/Editor/ProjectServiceOwnerLifecycleTests.cs` and `.meta`; concise clarification in `docs/contracts/project-service-lifecycle-v1.md`; this Result in `docs/tasks/TASK-190-owner-lifecycle-repair.md`. Existing `ProjectServiceLease.cs`, prior live evidence, workflow clarification and other sources were not edited.
- Repair: after exact-member, schema/project/instance, launch, sequence, UTC heartbeat, lease-state and bounded positive process identity validation, stopped owners return absent without process lookup. Active missing/exited processes and proven start-time mismatch return absent. Wrong executable, inaccessible/unknown process and malformed/foreign descriptors remain uncertain with diagnostics. The narrow internal path/lookup overload is the production wrapper's observation path; it permits isolated fixtures and exception injection without altering the Editor's project binding.
- Observation remains read-only; no descriptor cleanup or new lifecycle controller. The existing exclusive lease, prior-owner descriptor and stopped-before-release disposal mechanism remain authoritative and unchanged.

Exact command (repository cwd):

```powershell
& ./.codex-artifacts/task190-owner-lifecycle-20261105/Run-OwnerLifecycleChecks.ps1
```

- Two retained development executions: `attempt-20261105-112402` (~7 seconds) PASS, then `attempt-20261105-112451` (~5 seconds) PASS after making heartbeat parsing strictly ISO UTC and disabling SDK certificate generation. No failed compilation/runtime checks or original errors occurred. Both receipts contain only five CS8632 nullable-annotation warnings from compiling the unchanged lease source in the nullable-disabled isolated graph. Cumulative checks ~12 seconds, below the declared limits.
- Exact tested graph: the script copies the complete production `ObserveOwner` internal overload and `ReadOwner`, `RequireOwnerString`, and owner enum verbatim into `ProductionObservation.cs`, with the same schema/size constants; it compiles actual `Editor/Core/UnityResDBJson.cs`, `Editor/Core/UnityResDBProtocol.cs`, `Editor/Export/UnityResDBAtomicFile.cs`, actual `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProjectServiceLease.cs`, and the persistent new focused test file. NUnit is represented only by a local no-op `TestAttribute`; no production dependency or process identity implementation is stubbed. The outer Editor forwarding wrapper, static initialization and unrelated launch/readiness members are not compiled by this graph.
- SDK/runtime provenance: SDK 10.0.300, MSBuild 18.6.3; `net10.0`, Release, no external NuGet sources or packages, default installed framework runtime. Full SDK/runtime information and source hashes are in each attempt's `sdk-info.txt` and `source-pins.json`. No distribution/production packaging build occurred.
- Observation controls: 16 classifications cover matching current runtime, historical stopped PID with a throwing lookup proving no inspection, reused active PID, missing process, genuinely exited owned subprocess, inaccessible and unknown identity, wrong executable, foreign stopped project/instance, invalid heartbeat/sequence/start-time/launch/member set, and absent descriptor. Each persisted case checks unchanged raw descriptor bytes and expected diagnostics.
- Actual lease controls: exclusive contention refuses a second acquisition and leaves descriptor bytes unchanged; a stopped descriptor is deliberately staged with the real writer while the actual first lease is still held to exercise the stop-before-release tail, and observation is absent while acquisition still refuses. Actual disposal retains stopped bytes; a free lease takes over with exact prior stopped evidence, a stale active predecessor is retained with recovery marked, heartbeat advances, and a foreign descriptor refuses overwrite. A final exclusive file open proves failed-acquisition handle closure.
- Resource closure: all actual lease instances, process wrappers, owner streams and final lock probe use disposal; the one owned `cmd.exe /c exit 0` subprocess exited within its 10-second bound. No process was killed or associated through a reused PID. Generated fixtures, lock files, snapshots, owned SDK home/cache, build outputs and receipts are explicitly retained under `.codex-artifacts/task190-owner-lifecycle-20261105/` for independent review. No cleanup manager or silent evidence deletion was used.
- Environment: `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` was set before the first SDK invocation; SDK variables/caches were process-scoped and saved process values restored in `finally`. User/Machine tracked variable preservation passed (`persistent-env-after.json`, `environment-verdict.txt`). The first SDK run nevertheless printed that an ASP.NET Core HTTPS development certificate was installed; raw first-run output is retained. No certificate deletion or trust operation was attempted. Final script additionally sets `DOTNET_GENERATE_ASPNET_CERTIFICATE=false`, and the second run has no certificate-generation message. This unexpected SDK-local side effect is disclosed, not silently treated as absent.
- Preservation/pins: original allowed source/contract bytes are in `snapshots/` and `before-pins.json`; `stable-source-pins.json` pins the four implementation/test/contract files and exact script. `stable-evidence-pins.json` pins retained outputs, extraction, environment receipts and generated fixture bytes. No broad status/diff/history or external project access was performed.
- Limitations: method-level .NET compilation and tests do not establish full Unity compilation, Unity Test Runner results, real Service startup, runtime installation, live query freshness, or release acceptance. The persistent NUnit observation test was compiled/executed through its shared control body, not through Unity. No real ZT read, Unity launch, MCP, Full, observation recovery, publication or memory query occurred. Prior TASK-189 live STOP remains in force.

Completed: narrow owner classification repair and bounded actual-path/lease local checks are stable.
Next actor: Verifier
Next action: independent read-only review of this pinned snapshot and retained evidence; no repeated execution unless specifically justified by an evidence gap.

## Verifier A — 2026-11-05

- Verdict: FAIL. Read-only review; registered `resdb.verifier.standard` / `gpt-6.1-sol`; actual model/reasoning unavailable. All 5 source, 24 evidence and 1 task pins matched at review. Original stable task/pins retained under `review-a/` before this append.
- P1: Supervisor heartbeat formats quote literal `Z` with `DateTimeStyles.None`; framework parsing assumes local timezone. Verifier's narrow read-only framework probe confirmed `2026-11-05T00:00:00Z` parses with offset +08:00 in China Standard Time and fails the zero-offset gate. Valid stopped/active owners therefore become uncertain. Tests cover only `+00:00` serialization. Correct UTC interpretation and both representations need focused coverage.
- P2: new Editor test's unconditional recursive deletion in `finally` can replace an initiating assertion failure with a cleanup exception. Preserve the initiating failure and make cleanup exception actionable.
- Other owner/lease behavior, production extraction fidelity, read-only observation, prior-owner retention and contention protections reviewed consistently with scope. No Unity/live acceptance established. SDK certificate message remains a disclosed side effect; no certificate intervention or broad machine audit was performed.

## Corrective local slice B

- Continue under the user's existing implementation/self-check/direct-regression authorization; no new external operation or compatibility change. Preserve A's failed review and original development receipts.
- Fix only the two findings and their immediate regression: interpret supported `Z` as UTC, cover `Z` and `+00:00` under a non-UTC environment, and preserve the original test error if cleanup also fails while exposing the exact fixture and next cleanup action. Do not add a general cleanup/recovery framework.
- Reuse the remaining original 30-minute local check allowance (<=10 minutes each check), same exact focused script entry; no unrelated tests. Pin B separately without overwriting A evidence. Stable B triggers focused read-only recheck of these two findings and adjacent regression only.

## Next

### Coder stable result B — 2026-11-05

- Functional verdict: PASS (focused B self-check; Verifier A FAIL remains historical).
- Evidence status: WARNING (same extraction/Unity/live limitations and original SDK-side-effect disclosure as A).
- Same sole Coder/profile/registered model; actual runtime model/reasoning remain unavailable. No new scope, external operation, certificate intervention or compatibility policy.
- B changed only `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectServiceSupervisor.cs`, `Packages/com.rice.unity-resdb/Tests/Editor/ProjectServiceOwnerLifecycleTests.cs`, the existing exact ignored check script, and this task Result. Pre-B copies are retained in `slice-b-before/`; no A pins, snapshots or attempt receipts were overwritten. A's complete reviewed snapshot/pins remain in `review-a/`.
- P1 fix: `DateTimeStyles.AssumeUniversal` makes literal `Z` formats explicitly UTC while explicit offsets retain their meaning and nonzero offsets still fail closed. Added production-path controls for whole-second and fractional `Z` and `+00:00`, each active and stopped, preserving descriptor bytes. The harness requires and records a non-UTC environment; observed `China Standard Time`, `08:00:00`. No machine timezone was changed.
- P2 fix: the Editor test wrapper captures initiating failure, executes fixture cleanup, and throws an aggregate containing the exact original exception plus a cleanup exception retaining its original inner exception and exact fixture path/action. With successful cleanup, `ExceptionDispatchInfo` preserves original failure/stack. The persistent focused test's injected dual-failure control validates reference identity, fixture path and next cleanup instruction; it creates no failing filesystem fixture and leaves no cleanup debt.
- Same exact command: `& ./.codex-artifacts/task190-owner-lifecycle-20261105/Run-OwnerLifecycleChecks.ps1`. Same production extraction, actual source graph, SDK 10.0.300/net10.0 and actual lease controls as A; the harness additionally executes the persistent cleanup-failure test. No unrelated suite was added.
- B development receipts: `attempt-20261105-113042` (~8 seconds, exit 0) printed `Unhandled exception ... initiating assertion` during the intentional initiating failure before the aggregate was caught, despite completing every assertion and reporting PASS. This contradictory diagnostic was retained rather than accepted as final evidence. Replaced throwing during pending finally-unwind with explicit capture/cleanup/rethrow; final `attempt-20261105-113114` (~4 seconds, exit 0) has no unhandled-exception diagnostic and all controls PASS. Only the same five unchanged-lease nullable-context warnings remain. No assertion was weakened. A+B cumulative checks ~24 seconds, within original 30-minute allowance.
- Final checks cover the two findings and immediately adjacent unchanged owner/actual-lease regression. Resources use the same disposal paths; owned subprocess exited, lease handles and probe closed, fixtures/outputs retained under task ownership. SDK process variables restored and tracked User/Machine environment unchanged; no new certificate-generation message. A's disclosed first SDK side effect remains unresolved/disclosed, with no intervention authorized or attempted.
- Stable B review pins: `stable-b-source-pins.json`, `stable-b-evidence-pins.json`, `stable-b-task-pin.json` under `.codex-artifacts/task190-owner-lifecycle-20261105/`. Final functional evidence is `attempt-20261105-113114`; prior B diagnostic output is preserved separately. No Unity/full-supervisor compilation or live acceptance claim.

Completed: Verifier A's two findings corrected and focused local controls passed on stable B.
Next actor: Verifier
Next action: focused read-only recheck of P1/P2 and necessary adjacent regression against B pins.

- Actor: Verifier
- Action: focused read-only recheck of stable B; preserve Verifier A FAIL and all original evidence.

## Verifier B — final focused verdict, 2026-11-05

- PASS; original P1/P2 closed, no remaining material finding within this recheck scope. Strictly read-only source/evidence review; no tests rerun or SDK/Unity/MCP/real-project operation. Declared `resdb.verifier.standard`, registered `gpt-6.1-sol`; actual runtime model/reasoning unavailable.
- P1: `AssumeUniversal` corrects literal Z parsing while preserving nonzero-offset rejection. Final receipt records China Standard Time / +08:00 and production-path tests covering whole/fractional Z and +00:00 for active/stopped, unchanged descriptor bytes and no historical stopped-PID lookup.
- P2: explicit capture before cleanup preserves initiating exception via ExceptionDispatchInfo or aggregates it with the cleanup error retaining its original inner exception and exact fixture/action. Final harness invokes the persistent dual-failure test and validates exception identities and actionable path.
- Adjacent reviewed controls remain PASS: fail-closed unknown owners, descriptor preservation and actual lease contention/stopped tail/takeover/prior evidence/disposal/foreign-owner refusal. Final extraction is verbatim production observation/read-helper code; B production delta is parsing style only.
- All 5 B source, 24 B evidence and 1 B task pins matched; all six final compiled-source pins matched. Supervisor SHA256 `9327E6AD8D052F646628BA883C832E42E68D7537CF0C8C334ED1C2BDB0FAA257`; tests `6BCCB936FA8590EB4EE58DBE5B079A2C7EB4BD8221100E41762EBE1021925A05`; harness `01D4D4F84FBF14747238D0E60393AB09FFA34447D91B3CDEDA05AA976D8E4764`. Reviewed task/pins retained under `review-b/` before final append.
- Final functional receipt `attempt-20261105-113114` has no unhandled-exception diagnostic; environment receipt PASS. Intermediate contradictory diagnostic, A FAIL and original SDK certificate message remain preserved. Fixtures/outputs remain managed task evidence; injected cleanup failure created no actual cleanup debt.
- Evidence boundary: no full Unity compilation, Unity Test Runner, live startup/freshness or release acceptance. No real installation authorization is implied; TASK-189 live STOP remains intact.

Completed: workflow ownership/retirement rules and narrow local owner repair; independent focused recheck PASS.
Next actor: Planner
Next action: prepare a separate candidate/distribution and operational proposal if continuing toward real startup acceptance; do not resume the stopped live attempt or install automatically.
