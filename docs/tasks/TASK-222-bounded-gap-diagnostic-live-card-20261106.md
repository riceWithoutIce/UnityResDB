# TASK-222: Bounded gap diagnostic live card

## Status

STOPPED / FIRST ANOMALY RETAINED — 2026-11-06. Originally proposed after TASK-219 phase2 proof
construction repair and TASK-221 bounded diagnostic sampling are local PASS.
This card froze one independent live attempt, subsequently authorized and stopped.

## Attempt closeout

The diagnostic observer received WinError 2 opening the committed
`project-service.json`, outside this card's WinError 32 exception. Recovery and
Full were not submitted; tool_calls=0 and target_writes=0. The collector was
cancelled and the driver did not start. Preserve the sealed attempt under
`.codex-artifacts/task217-live-tooling-preflight-20261106/live-attempt-222/`;
do not reuse this attempt or its unused quotas.

Subsequent TASK-223 local diagnosis independently reproduced WinError 2 and 32
using the actual status and owner publishers. It does not retroactively pass
this attempt or establish its historical cause/freshness. No new live attempt
or diagnostic policy expansion follows from that local evidence.

## Objective

Use the already installed consumer in `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`
to distinguish short committed-file sharing gaps from persistent observation
failure while exercising the explicit recovery → Full baseline path. The
diagnostic observer may record approved sharing gaps, but no gap can produce a
freshness PASS.

## Fixed envelope

- Create one new evidence root after fresh admission; do not reuse TASK-218 output.
- Reuse the reviewed TASK-217 stable tools and the TASK-219 phase2 proof repair.
- Add the TASK-221 diagnostic sampler as a separate observer process; keep the
  formal first-anomaly observer semantics unchanged.
- No package/runtime installation, Unity restart, Retry Service, Pause/Resume,
  second Recovery, second Full, retry, reconnect or target reset.
- One stdio connection and exactly four calls: status, old Material,
  post-Full status, require-fresh Animation.
- One user Recovery Observation click and one user Full Rebuild with a 120s
  configured stop budget.
- Recovery observation window: at most 60s. Full observation: at most 180s.
  Each tool call: 30s; cumulative tool budget: 120s. Final observation: 30s.

## Diagnostic gap policy

The diagnostic sampler performs one read per polling cycle. It may record only
`WinError 32` for the committed `service-owner.json` or
`project-service.json` paths. A continuous gap is bounded at five seconds;
other errors, unapproved paths or the bound stop the attempt. A recovered read
does not erase the earlier gap. The result carries `diagnostic_gap_seen=true`
and is ineligible for freshness whenever any gap occurred.

## Admission and stop rules

Before starting any observer, collector or bridge, fresh admission must verify
current Unity/Service PID and start identity, launch identity, advancing
heartbeat, installed package/runtime inventory, active generation, scope/profile,
historical controls and empty pending controls. The repaired phase2 proof
builder must pass locally against this attempt's phase1 gate before phase2.

Stop at the first identity or heartbeat drift, malformed response, unexpected
worker/control, missing Recovery or Full publication chain, non-approved read
error, five-second diagnostic gap, timeout or closure error. Preserve all raw
evidence. Do not retry or reconnect.

## Acceptance boundary

This card can establish a bounded diagnostic result and, only when no gap is
observed, may continue to the ordinary freshness predicates. It cannot claim
freshness from a recovered diagnostic gap, a status response, a new epoch or a
successful Full label alone. Full success requires the independent
`fence → prepared → applied → lifecycle/result → generation/manifest/receipt/coverage`
chain.

## User decision

No live operation is authorized by this document alone. Starting the attempt
requires explicit authorization for one Recovery and one Full because they
change project-owned observation, queue, worker and selected-generation state.
