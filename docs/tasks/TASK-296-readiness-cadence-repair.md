# TASK-296: Align observer sampling cadence with the readiness age bound

## Status / authority

COMPLETE_LOCAL_INDEPENDENT_PASS. Direct helper timing repair after TASK295 STOP
under existing development/fix grant. TASK295 consumed1connection/1query/0Recovery/
0Full and cannot resume. No new live attempt or target operation.

## Execution Profiles

Subagent; Coder resdb.coder.deep,Verifier resdb.verifier.deep; native main inherited
model/reasoning,no override,unknown backend metadata disclosed. Sole Coder writer
then stable independent scoped Verifier; Parent waits without changing-file review.

## Objective / hypothesis

Diagnose exact TASK295 refusal from retained latest/ready bytes+timing. Readiness
age1.0480807s correctly refuses1s; old observer cycle~0.5106s plus unconditional
post-cycle sleep~0.25s plus next capture~0.4218s can exceed1s before next publication.
Inspect actual end-to-end clock/capture/publication/read/wait path. If supported,
replace unconditional extra sleep with a monotonic start-to-start cadence that
subtracts completed cycle work. Never refresh timestamps without new sampling,
increase1s/5s bounds,ignore refusals or add retries. Saved timing gives bounded
local hypothesis,not global throughput/real stability guarantee.

Fresh report `.codex-artifacts/task296-readiness-cadence-repair`; preserve all
revision10 source/raw/attempt/TASK295 report, prior bundles and installed product.
Minimum selected derivation or coherent revision11 as needed. Prospective roots
field-attempt-296-candidate-01 and revision11 snapshots/field296 remain absent.

## Acceptance / scope

- Verify exact refusal raw hashes/parsed sample/comparison age and saved cycle
  publication overlap. Artifact-only confirm first status whole data/freshness,
 1connection/1query/0actions,7-child closure/153point-protection and limitations.
- Actual selected observer.run loop with deterministic monotonic clock and
  explicit synthetic Monitor/native-publication timing adapters reproduces old
  cadence refusal and checks corrected cadence over same saved-duration sequence.
  Exercise quick/slow/over-budget/delayed publication,backward/nonfinite clock as
  existing contract requires; no requirement to guarantee OS scheduling latency.
- Bound wait accounting to cycle-start through capture and both publications;
  cap cooperative idle sleep at original.25s,avoid busy-wait/negative sleeps,
  preserve finite sampling/output budgets,terminal STOP/cancel/gap checks and
  resource release. A genuinely stale sample still rejects at exact original1s;
 5s invalidation/gap ineligibility,lease/nonce/current-action binding unchanged.
- Proportionate actual selected entry/owner normal+failure shutdown regression;
  reuse unrelated admission/coverage/receipt suites. Local subprocess/stream/
  lock closure explicit. No broad performance benchmark or product refactor.
- Actual final unpatched pins/bound Assert-Local254 if coherent graph changes;
 20roles/dependencies/source closure. Changed action C#6/wrong-target if bytes
  change. No import/pin/hash monkeypatch masks true executable path.
- Stable source/seals/provenance and independent focused actual-loop rerun;
  preserved original local failures. Local result not field/freshness PASS.

## Protection / effects

No target reads/writes,Unity/MCP/live connection/query/control/Recovery/Full,
install/restart/config/asset change,FixtureProject/ZT,AIServer/network/Git/deletion.
Only owned local fixtures/processes. Parent retains evidence until explicit
retirement; close owned resources on affected exits. In-scope narrow corrections
autonomous; report actual semantic conflict rather than weakening correctness.

## Result / Next

Coder complete: LOCAL_PASS_READY_FOR_SCOPED_INDEPENDENT_REVIEW; revision11
frozen. Sole semantic change observer.run cycle cadence; sample timestamp and
1s/5s bounds unchanged.11 actual-loop scenarios,10 focused boundaries,7 owner
normal/failure checks37 children, artifact-only TASK295 STOP_READINESS confirmation
and final actual pins/bound PS/C#6/wrong-target/hash checks PASS. See
.codex-artifacts/task296-readiness-cadence-repair/RESULT.md, source-provenance.json
and final-check.json. Prospective roots absent; no target/live operation.
Native model/reasoning inherited,no override; exact backend metadata unavailable.
Parent dispatches stable narrow independent Verifier; Coder stopped writing.
TASK295 remains permanently stopped; no field continuation automatically granted.

Independent Verifier: PASS_LOCAL_SCOPED_INDEPENDENT_REVIEW, no actionable findings.
Report: `.codex-artifacts/task296-readiness-cadence-review/REVIEW.md`.
Independent reruns passed11 actual-loop scenarios,10 boundaries,7 owner checks
(37 children released),actual pins/bound PowerShell and exact action C#6/wrong-target
checks.77 seals and510 protected originals unchanged; prospective roots absent.
Saved-duration replay reproduced old1.0480807s refusal; corrected loop selected a
newer sample aged0.5375018s. Genuine stale samples still reject. Synthetic clocks
and adapters do not prove real scheduling stability or field freshness.
Manifest3035addc72ce59d41cbe5320439b0bb1c846a4eeabf25334b8b70f124e105d40;
seals70f5ccfaaf908c216f409094da201a4949d61e7291c93ceaac2717f810023384.
All owned resources closed. Parent retains evidence until explicit retirement.

Completed: Local cadence repair and independent narrow verification.
Next actor: User
Next action: Decide the separately recorded fresh field attempt; do not resume TASK295.
