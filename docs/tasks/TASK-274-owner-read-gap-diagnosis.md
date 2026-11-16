# TASK-274: Diagnose owner read gap

## Status / authority

DONE_OFFLINE_DIAGNOSIS_VERIFIED. Parent: stopped TASK272 and verified TASK273 reader repair.
User continuation authorizes retained-gap diagnosis and necessary local controls.
No new live attempt,consumer read or Recovery/Full under this card. Preserve all
old STOPs,raw records,pins/results and unrelated source state.

## Execution Profiles

- Execution mode: subagent; Coder resdb.coder.deep; Verifier resdb.verifier.deep.
- gpt-6.1-sol,native inherited reasoning/no override. Sole writer then stable review.
- Parent does not duplicate diagnosis while writer executes.

## Objective

Determine what TASK272 evidence establishes about service-owner.json WinError2.
Last six raw owner records show the same process31668/start identity/launch and
increasing active heartbeat through06:49:28.8001607Z; read gap recorded29.271480Z.
Caller then observer_not_ready. Exact historical missing operation is now retained
as target.read_shared,unlike older TASK245. Do not infer a restart,delete actor,
specific writer operation or transient gap duration beyond retained evidence.

## Scope

New `.codex-artifacts/task274-owner-read-diagnosis` tools/evidence/report only.
Read frozen TASK272 native raw/events/timing/gap/closure and relevant selected
reader,Monitor/Caller and production ProjectServiceLease.WriteDescriptor source.
Investigate actual File.Replace + exact native reader behavior in owned synthetic
paths on Windows using existing runtimes. No target/MCP,real product helper,
install/restart,product/source/candidate pin edit,dependency installation,Git
mutation,deletion or AIServer. Python children -B; bound pwsh runtime descriptor.
Local probe processes may run only against exact owned fixtures and must close.

## Acceptance

- Bind a concise evidence timeline to exact raw record digests and caller/owner
  STOP; establish what is and is not known about read operation/WinError/identity.
- Trace writer owner publication and reader call with correct Windows API types.
  If reproducing File.Replace concurrency,use actual unchanged production
  WriteDescriptor method/body or disclose exact stand-in boundaries. No injected
  delete/move interval as natural File.Replace evidence. Record provenance.
- Bounded natural Windows reproduction uses owned directory,actual File.Replace
  and exact selected read_shared; asserts complete valid snapshots when reads
  succeed,records API operation/error and writer errors,counts/elapsed/closure.
  A zero-gap run is inconclusive for historical cause,not proof of impossibility.
  A deterministic injected missing/sharing case may separately verify reader
  error attribution and fail-closed observer semantics,never replace natural proof.
- Do not retry within reads or relax gap/readiness/freshness/1s/5s/250ms rules.
  Do not implement product synchronization or fresh semantics from an unproven
  attribution. Report concrete local defect if found and its narrow repair option.
- Proportionate bounded controls; no broad suite or indefinite race search. Stop
  when sufficient mechanism evidence or bounded inconclusive result is reached.
- Stable Result/source/evidence seal then independent focused read-only review;
  reviewer reruns only decisive focused control if proportionate,not full audit.

## Ownership / result

Coder owns original synthetic child handles/streams and closes them on success,
failure,cancellation; report failed reclamation separately. Retain all new probe
fixtures/evidence under Parent ownership until issue closure/approved retirement.
Final diagnosis states evidence class,remaining uncertainty and next repair or
measurement decision; no unsupported product defect/freshness/release claim.

## Result / independent review

PASS offline mechanism diagnosis. Two bounded natural Windows probes using exact
unchanged WriteDescriptor body and selected read_shared produced74589 complete
valid successful reads,total CreateFileW error2=319/error32=117,writer errors0.
No injected deletion,no retry within a read; every successful snapshot checked.
Synthetic payload/scheduling/type boundaries disclosed. Historical error2 is
confirmed at CreateFileW; actual historical writer operation/duration/recovery
and actor remain unknown. No historical restart or data loss established.

Stable result `.codex-artifacts/task274-owner-read-diagnosis/RESULT.md`;
seal2b5b033d419bde94b4a1477835da9170f7f5efb884fb0d12808421d3bab554f2.
Independent review PASS,23 sealed files/eight historical digests/six owner raw
digests match; extraction/API/runtime provenance verified. Review:
`.codex-artifacts/task274-review/REVIEW.md`. No additional natural rerun needed.
Both synthetic child processes exited,streams/handles closed,both roles released.
No consumer/MCP/newfield/Recovery/Full/product/candidate change or deletion.

Parent next direction: local design/repair of owner publication/read coordination,
covering racing new opens as well as old snapshot handles,using existing ownership
and lifecycle rules. Do not relax missing/identity/freshness checks,add hidden read
retries,or resume stopped TASK272. Preserve current parser repair as standalone
until a future reviewed candidate integrates both changes. Existing local repair
authority covers implementation decisions; any later install/field effects need
their applicable concrete operational envelope,not blanket unlimited attempts.
