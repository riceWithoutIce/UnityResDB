# TASK-134: Material fix delivery and Full Rebuild observation

## Status

WAITING_HUMAN_READINESS — 2026-10-20. User agreed to independent TASK-133
review, then one new delivery/install/ValidateOnly and one human-started Full
Rebuild. User selected **1800 seconds** again and confirmed the exact selected
ZT consumer is closed and will remain closed until installation completes.
TASK-132's earlier run authorization is consumed; this is a new single attempt.

## Execution Profiles

- Execution mode: subagent, per the User's explicit correction on 2026-10-20.
  Do not dispatch across conversations without an explicit User request.
- Coder/operator: current session preserves its completed preparation and is the
  sole operational writer for this bounded delivery; no concurrent writer.
- Verifier: `resdb.verifier.standard`, independent read-only subagent after a
  stable snapshot. TASK-133 source review precedes delivery; TASK-134 lifecycle
  review follows terminal freeze. The user authorized this review sequence.
- Reasoning: native inheritance from the owning main session at each dispatch;
  no override. Do not claim an independently unexposed runtime setting.

## Objective and source

Validate the material compatibility repair on the same real consumer. Separate
delivery/lifecycle safety, complete-index publication, the unchanged <=600-second
performance target, and performance attribution. A longer observation allowance
is not a performance acceptance or completion forecast.

Prerequisite: independent TASK-133 stable-snapshot review passes. Accepted input
candidate: 386 tested inputs, digest
`25ab51221ed601dcfabe6fbab344d842394a8d9f93695931e81fad803a219e19`.
Manifest `.codex-artifacts/task133-material-collections/stable-snapshot.json`,
SHA256 `5117790fa92b96919408fefead4fbeb43cf58d24175c49e669c733c9a86b40d3`.
Only the declared TASK-133 changes distinguish this candidate from TASK-132;
unexplained drift stops admission. Preserve frozen evidence and dirty state.

## Scope and handoffs

1. Reuse TASK-132 guarded administrative scripts with retained direct provenance.
   Adapt only task/release/source/previous-install bindings and source count.
   Keep 1800000 ms run budget, 30-second sampling, 64 samples, existing admission
   window and terminal grace; performance target remains 600000 ms.
2. After review PASS, create one unique local release `task134-zt-20261020a`,
   verify distribution, install into the exact previously selected `<zt-client>`
   binding (never substitute another checkout), bind only ResDB package literals,
   then run installed launcher ValidateOnly once. One absolute 600-second delivery
   budget covers baseline/setup/restore/build/verify/install/ValidateOnly.
3. Back up raw manifest/lock bytes and preserve settings, queue/history, active
   generation, user resources, old releases and unrelated repository state.
   Require closed consumer and stopped service/claims/requests through existing
   ownership checks. Never terminate an external process to obtain admission.
4. Human reopens Unity and confirms clean compile / Server ready, without starting
   indexing. No automated Unity/MCP/BatchMode/UI launch, Retry, Start or Cancel.
5. Capture readiness; arm exactly one attributable live observer before asking
   the human to set **1800 seconds** and start Full Rebuild once. The product
   deadline starts at durable ClaimUtc. Keep the parent active through terminal
   capture; no extension/rearm/retry after failure or budget stop.
6. Preserve raw terminal/error, command/claim/job/Worker identities, actual profile,
   counts/bytes, phase timings and exposed candidate/validation/publication data,
   CPU/memory including gaps, active generation, command closure, Worker exit and
   owned staging cleanup. Freeze source/release/binary/evidence identities, stop
   writes, then obtain one independent read-only lifecycle review.

## Constraints and stop rules

- No production repair/tuning, broad tests, resource-body reads, consumer SQL,
  external scan, Unity/MCP control, AIServer Memory/Wiki, clean/reset, commit/push
  or remote publication. Product indexing uses its normal configured scope.
- Do not rerun TASK-133 accepted focused suites. Ordinary release/distribution
  verification is permitted through existing guarded tooling.
- Every SDK entry forces `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; retain isolated
  child setup and persistent-environment comparison. No standalone SDK probes.
- Stop at the first executable/source-binding/admission/ownership failure;
  preserve the original result. No automatic repair/reinstall/new attempt.
- Do not infer speedup/regression from unequal partial workloads or add nested
  timings as wall time. Unentered stages are unavailable, not measured zero.
- Findings return once to the user; no independent-review edits or Coder contact.

## Acceptance

- [x] TASK-133 independent source review accepted; delivery source matches preparation.
- [x] Release/Package/build/Runtime/consumer identities bound by delivery receipts;
  terminal build-binary inventory and independent lifecycle review remain pending.
- [x] Protected state preserved; distribution/install/ValidateOnly pass.
- [ ] Human compile/readiness and one live observer precede one 1800-second run.
- [ ] Original terminal and safe closure/Worker exit/owned cleanup evidenced.
- [ ] COMPLETE/INCOMPLETE, PUBLISHED/NOT_PUBLISHED and <=600-second outcome reported
  separately; missing stages/sample gaps and attribution limitations preserved.
- [ ] Stable terminal snapshot independently reviewed.

## Result

Independent TASK-133 review passed, then one guarded delivery/install/ValidateOnly
completed in 121.843 seconds. Human readiness passed, one observer was armed, and
the user started exactly one Full Rebuild with the agreed 1800-second budget.

The run traversed 133989/133989 records but ended `completed` with
`worker_phase=blocked`, `command_publication=not_published`,
`first_full_complete=false`. The authoritative ack is
`index_worker_cancellation_grace_exceeded` / `Fast Full Rebuild blocked without
publication`. Worker exited and command closure was observed; no retry or
external process termination occurred. Independent Verdict:
**Functional PASS / Full Rebuild INCOMPLETE-NOT_PUBLISHED / Performance FAIL /
Evidence WARNING**.

The Full Rebuild publication path is a **BLOCKER** requiring User/Planner
decision before any repair or new attempt. The <=600-second target remains
unmet. `fast-staging` retains one job directory; classify as P2/FOLLOW-UP cleanup
and preserve it until separately authorized. Worker phase timing is missing and
failure attribution is not precise enough to claim a root cause. No product
resource/config damage is evidenced; package/runtime inventories and manifests
are intact. Full report: `.codex-artifacts/task134-zt-20261020a/independent-verdict.md`.

No further run, cleanup, repair or tuning is authorized by this result.

## Timing comparison — 2026-10-20

TASK-134 processed 3,589 more records than TASK-132 and reached 100% traversal,
but its authoritative job duration was 1,812.348 seconds versus 1,706.320 seconds
to TASK-132's 97.32% stop. Whole-job throughput was approximately 73.96 versus
76.43 records/second; this includes different stop points and TASK-134's
post-traversal cancellation/publication tail, so it is not a controlled parser
benchmark. TASK-113's 52.67% partial run is also not comparable because it has a
different scope hash and stop budget.

TASK-134 first observed 133989/133989 at about 1,650.817 seconds, then spent
approximately 161.5 seconds in an unmeasured tail before the blocked,
not-published result. The <=600-second target remains unmet by about 3.02x.
Detailed calculations and phase limits are retained in
`.codex-artifacts/task134-zt-20261020a/timing-comparison.md`.

## Routing correction — 2026-10-20

The earlier independent-session TASK-133 review validated snapshot identities,
but after context compaction returned an unrelated TASK-009 answer. That return
is invalid for TASK-133 and is not a PASS. No delivery or real-run attempt was
consumed. The user explicitly corrected the workflow to subagents; a fresh
independent read-only subagent now reviews the same unchanged TASK-133 snapshot.
No further cross-session message was sent. Preserve the original TASK-133 card
and immutable snapshot as historical Coder evidence; this record supersedes its
pending session-review routing only.

## TASK-133 review admission — 2026-10-20

Independent read-only subagent returned Functional PASS / Evidence WARNING,
zero BLOCKER/P1/P2 or required repair. The immutable389-file source snapshot,
19 evidence/baseline files and386 tested-input bindings matched. Parent retained
the returned report in the new task's evidence directory. Preparation captured
matching 386 source inputs and 143 Package inputs; 15 copied administrative scripts
parsed successfully. No executable delivery or real run preceded review PASS.

## Delivery Result — 2026-10-20

Single guarded delivery PASS in **121.843 seconds**, within the one 600-second
absolute deadline. All nine stages exited zero without timeout or repair/retry:
baseline, protected-before, publish, verify-release, install, package binding,
validate bindings, installed admission and protected-after. Installed launcher
ValidateOnly exited zero. Persistent environment unchanged. No external process
termination or automated Unity launch/control occurred.

Release `task134-zt-20261020a`: Package 143 / Runtime 244 files. Runtime manifest
SHA256 `a7adb4badde3be74d3eec319a7f1ec95d73b7b06b9b9ed5f47c8022cd1650edf`.
All 386 tested source inputs and 143 Package source inputs match before/after
delivery; source and Package deltas are empty. Old installed release inventory,
protected repository/consumer state, old release metadata and active generation
were preserved under existing checks.

Evidence: `.codex-artifacts/task134-zt-20261020a/` delivery-result,
delivery-source-package-binding, publish/install/distribution/admission receipts,
protected before/after and raw per-stage logs. Actual saved JSON receipts are
authoritative; inherited console Select-Object summaries emitted null fields for
ordered dictionaries, while saved receipts and process exits independently pass.
No console-format repair or additional invocation was performed.

Next actor: human. Reopen the exact selected ZT consumer; confirm successful
Unity compile and Server ready **without starting an index**. Parent then captures
readiness and arms exactly one live observer before the one human-started
1800-second Full Rebuild. Observer and real run have not started.
