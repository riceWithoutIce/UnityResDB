# TASK-366: Test-state adapter POC

## Status

OFFLINE_POC_COMPLETE / INDEPENDENTLY_VERIFIED / COMPLETE_IDLE_UNPROVEN / NO_PRODUCT_INTEGRATION.
Parent task: TASK-365 / explicitly approved offline internal adapter POC.
P1: 26/26 assertions; P2: 8/8 assertions, both independently reproduced. Passing controls do not prove idle.
The P1 TestRuns-only and P2 RunData + TestRuns snapshots lack complete initial/terminal idle evidence.
Earlier handoff/next-verifier text below records historical stages; final closure is authoritative.
User approved proposal with 同意; source-origin correction and official package source-only download remain within approved research.
Current paths and all Git history checked before assigning TASK-366; no prior card found.

## Execution Profiles

- Execution mode: subagent.
- Sole Coder: resdb.coder.deep; requested registry model gpt-6.1-sol.
- Verifier: resdb.verifier.deep after stable Result.
- Reasoning: native main-session inheritance; actual dispatch backend metadata unavailable, no assumed level claimed.
- Selection: internal state/lifecycle identity and conflicting source evidence.

## Objective and hypothesis

Test whether exact UTF 1.1.33 internal state supplies complete initial/terminal idle evidence for UTF-managed jobs.
Fail-closed controls passing is distinct from supporting the idle hypothesis.
No artificially asserted initialization/cleanup fence or N-tick heuristic may supply missing evidence.

## Scope and authorization envelope

Only new code/generated evidence in `.codex-artifacts/task365-internal-adapter-poc-20261117/` plus this card.
Actual minimal UTF source compiled unchanged with clearly marked Unity/dependency doubles.
No publisher, gate, coordinator, dependency, asmdef, installed package or existing dirty-work edits.
No Unity/ZT/MCP/real Service/UI/network except public source retrieval; no install, commit, push or memory writes.
Official tarball is source material, not an installed or executed package; isolated source execution is managed harness only.
Owned resources: synchronous SDK child commands, disabled build servers, task-local environment/cache/temp.
Evidence/build/source retention owned by this task, until user-approved evidence retirement; no service or callback registration in Unity.

## Verification

Pin official registry metadata, tarball shasum, source hashes, package/assembly/member shape.
Compile four exact official source files: TestJobRunner, TestJobDataHolder, TestJobData, TestTaskBase.
No TestRunnerApi/legacy launcher runtime compilation; their source is a read-only oracle.
Exercise reload serialized state, late attach/setup/postcallback cleanup, cancellation/error/aggregate error,
source/version/member/assembly mismatches, exception/null and stale observation epoch.
Raw failure logs retained. Existing isolated SDK wrapper forces PATH policy, compares User/Machine persistent environment, restores process values.

## Result

2026-11-17: **policy fail-closed PASS; complete idle hypothesis REJECTED; no product integration**.
Final managed build (attempt 3) succeeds: zero errors, three CS0649 warnings on unchanged official fields
normally assigned by omitted Unity tasks. 26 focused assertions pass, including four active observations;
there is no fabricated idle positive or claim that always-unknown solves the goal.

Key experimental counterexample: actual official TestJobRunner.StopRun clears isRunning/removes its job
before exception logging and RunFailed. Injected RunFailed reentry observes naive job-active=false while
framework notification is executing; the candidate policy correctly returns unknown. Fresh empty state
has no complete initial/terminal proof either. Missing invariant: framework-owned initialization/completion
barrier covering all remaining runner/notification/launcher work. No N-tick or caller flag can prove it.

TASK-365 source conclusion needs correction: its 1.1.33 tag URL package payload said version 1.3.4.
Official registry exact 1.1.33 archive shasum was verified before selective source reads. Actual 1.1.33 getter
reads RunData.isRunning, holder has no m_Runners, StopRun has no Dispose. Original evidence untouched.
Mirror tag peeled commit 07e70135879aba310eac100ad9c43c356160107e source files match the official archive;
the cause of old payload mismatch is unestablished. origin-and-result.json preserves identities/hashes.

The source content/shape pin belongs to an offline harness; no installed Unity assembly identity was read
or admitted. Unity native serialization, Editor initialization/order, real callbacks/suppression, and target
package acceptance are NOT RUN. Structural task probes and source oracle are explicitly distinguished in README.
Baseline getter's RunData source differs from registered jobs; no full getter/class execution is claimed.

Initial failures retained: nonexistent 1.1.33 TaskList.cs GET 404 (real list inline in runner), absent root
global.json and guessed RunData path probes. No compile/control failures. SDK first-use banner claimed HTTPS
certificate installation; read-only CurrentUser/My+Root inspection found only preexisting-date certificates
(2019/2024/January 2026), none dated this run. No pre-run store snapshot, so general store delta is unproven;
no certificate deleted/modified. Subsequent script disables SDK certificate generation in process environment.
All three SDK attempts report persistent User/Machine environment unchanged and process policy restored.
No owned long-running services or Unity registrations; temporary tamper fixture and empty task temp removed.
Retained cache/build/raw source/evidence belong to this task until explicitly approved evidence retirement.

Requested Coder profile/model: resdb.coder.deep / gpt-6.1-sol; reasoning inherited without override.
Actual backend dispatch metadata unavailable. No product, old card, old evidence, plan or dirty-work writes.
Evidence README and stable-result.json in `.codex-artifacts/task365-internal-adapter-poc-20261117/`.
Coder stops writing after stable manifest. Next: independent Verifier against this frozen snapshot;
complete idle remains unsupported, and no READY/Full/Recovery/Unity acceptance is asserted.

## P2 joint-state completion — 2026-11-17

Parent Planner routed the remaining already-approved joint-state POC after the source correction:
join real 1.1.33 RunData with TestRuns, rather than generalizing P1's TestRuns-only rejection.
Same profiles, protected objects, source-only scope and authority; no new product/live effects.
P1 root, seal and results remain unchanged. This is an append; original card bytes are preserved in P2's
task366-pre-p2-append.md for the old 61-file manifest's card entry.

New root: `.codex-artifacts/task365-joint-state-poc-20261117/`. New authored C# file: Joint.cs only.
Actual official RunData.cs compiles unchanged alongside P1's four real source files; dependency settings and
singleton/Unity integration remain explicit doubles. All 276 official archive C# read paths are pinned in
archive-csharp-read-manifest.json; new source-pin.json binds additional sources and reused dependencies.

One extra build/run succeeds, 0 errors/4 original normally Unity-assigned field warnings, 8/8 assertions PASS.
Real compiled RunData stays its default false without harness writes through actual RunJob and RunFailed
reentry. TestRuns is then empty/false while failure notification executes. Joint reader returns unknown.
Command-line flag=true input is separately marked structural and only verifies union-policy active branching.
The real TestStarter/Executer were source-audited, not executed; no real callback/Editor ordering claimed.

Official archive's only explicit RunData flag assignment is TestStarter.UpdateWatch line 46=true, before
settings/callback setup and run execution. There is no explicit false write; TestJobRunner does not drive
that flag. The joined snapshot improves active detection but cannot prove idle when both sources are empty.
Missing invariant: framework-owned initial/terminal boundary spanning scheduled startup and post-removal
logging/failure notification. **This specific combination lacks complete idle proof**; no conclusion about
every possible internal adapter, no idle branch or N-tick assumption.

SDK wrapper forced certificate generation off; no certificate-install banner this phase. Persistent User/Machine
environment unchanged, process policy restored; empty temp retired, synchronous children complete, no services.
New stable-result.json seals P2 for original Verifier's narrow follow-up; Coder stops writing after sealing.

## Independent verification and final closure — 2026-11-17

Approved bounded offline POC is complete. P1 independently passed 26/26 assertions, zero build errors
and three expected official-field warnings. P2 independently passed 8/8, zero errors and four expected
official-field warnings. No actionable P2 defect or additional verification remains in this scope.

- [P1 independent report](../../.codex-artifacts/task365-poc-verifier-20261117/REVIEW.md), SHA256
  `EC72600D124EEA8CE41BC30C0A92FD38FA71E5F9FCBB3C890181EF8105336A54`.
- [P2 independent report](../../.codex-artifacts/task365-joint-verifier-20261117/REVIEW.md), SHA256
  `C9B8DB1B0D56A7EA79B0EF144678B670F4567E3114AD8420777206E8F1192328`.
- P1 seal: `8C29161C2F0E18AB69C89CBF82B2C27D90BABDDAEAEE64E33A345D9C2ACB1315`, 61 entries.
- P2 seal: `087D73D2E45F27CD7255D755D968D3CC48695E171FCF811DC366FF062F65B418`, 25 entries.

Verifier confirmed both seals before/after execution, including preserved pre-append P1 card bytes;
independently matched official archive provenance and all 276 C# audit entries. This final documentation
closure changes no sealed harness/source/log file. Pre-closure card and related document snapshots are
retained in [closeout evidence](../../.codex-artifacts/task366-closeout-20261117/preclose-snapshots.json).

The executed joint counterexample is specific: actual official runner removes job activity before failure
notification, while actual compiled RunData remains its managed default false. Both sources read false
during notification reentry. Thus neither tested snapshot can certify complete idle; controls correctly
return unknown. This is not a finding that every possible internal mechanism is unusable. Native singleton,
serialization/domain reload, full TestRunnerApi/UI execution, installed assembly identity and real Unity
callbacks remain outside acceptance. Source reachability is not full API execution evidence.

Decision: do not integrate this reader or enable READY. Product publisher still reports testing=unknown;
complete automatic maintenance readiness remains unsolved. No product integration, dependency change,
ZT/Unity/MCP/live Service operation, package installation or foreground control occurred in this POC.
Owned synchronous runs are complete; retained sources/builds/logs are evidence, not running services.

Next design direction, not executed here: identify a framework-owned initialization/completion boundary
that covers scheduled startup and work after job removal, or explicitly agree revised supported conditions.
Neither a caller assertion nor several quiet ticks silently supplies the missing guarantee. TASK-365 and
TASK-364 source-origin attribution is corrected; previous evidence remains immutable.
