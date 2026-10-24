# TASK-102: ZT observation reuse measurement

## Status

DONE

- Parent: TASK-101, source/generated repair closed with PASS.
- Active actor: none; independent read-only operational review PASS on
  2026-10-16. Diagnostic task is complete; Full Rebuild remains incomplete.
- Consumer: `F:\work\ZT\Client`.
- User authorized the coherent Coder-to-Verifier chain and one representative
  operational measurement on 2026-10-15 with "同意". Human Unity actions remain
  explicit handoffs.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: one release/install/run crosses source identity, consumer
  binding, process lifecycle, nested timing, memory, publication and cleanup.
  The parent waits through the serial chain; the Coder is the only writer.

## Objective

Measure the effect of TASK-101's observation-boundary repair in the real ZT
consumer. Produce attributable preparation and candidate evidence, compare it
with TASK-100 while disclosing workload/cache differences, and determine
separately whether the run completed and published a valid Full Rebuild.

This task does not assume that source/Harness results imply a real speedup. A
partial or cancelled run can provide valid diagnostic evidence but cannot prove
complete indexing or the `<=600s` target.

## Frozen source and release

- Required source snapshot:
  `bbf5322bc73397d55e935fdc0efc65b7c7341d21b5d6c073a3542f3d0cc73e6b`.
- Required repair run evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task101-repair1-frozen01/result.json`.
- Publish one workspace-local Package/Runtime release under
  `dist/<package-version>-<release-id>/` from this exact accepted source.
- Verify package/runtime inventories and active pointer before installation.
  Preserve all historical releases, consumer data and existing evidence.

## Operational scope

1. Confirm ZT is closed and no target-owned active run exists.
2. Install the same Package/Runtime snapshot into the consumer, changing only
   the ResDB package binding, matching lock entry and project-local Runtime
   pointer. Preserve exact backups/deltas and old releases.
3. Human reopens ZT and confirms Unity compilation without errors. Read-only
   checks bind project, instance, configuration, profile, Service and release.
4. Prepare bounded observation before the command starts. Human starts exactly
   one existing `First Full Index`/Full Rebuild command with a `750000ms` stop
   budget, retaining current v2 scope, exclusions, large-YAML deferral,
   scheduling, memory and resource limits.
5. Observe one run to its safe terminal boundary. Record preparation total and
   components, candidate/route progress, memory observations, result reason,
   active generation/publication, claim/ack/command closure, Worker exit and
   staging cleanup.

## Human and safety boundaries

- User controls closing/reopening ZT and visible Start/Cancel actions. Agents do
  not launch Unity/BatchMode, click controls, submit equivalent commands,
  terminate processes or reconnect/reconfigure Unity MCP.
- If the run reaches the stop boundary, ask the User for one manual Cancel when
  needed. Distinguish cancellation request, Worker exit, publication and command
  closure. If Cancel is unavailable or cleanup remains unresolved, stop and
  return the state to User/Planner; do not force termination or retry.
- One release/install attempt and one real run only. Stop on publication/install
  failure, identity drift, ownership uncertainty, protected-state change, first
  terminal failure/crash/cancellation or unusable evidence. No automatic rerun.
- No source edits, schema/policy/concurrency/memory changes, UI work, private
  Dataset/resource scan, SQL, AIServer Memory/Wiki, unrelated suites or full
  regression. No persistent environment/PATH writes.

## Acceptance and reporting

- Diagnostic verdict covers release/install identity, measurement attribution,
  terminal evidence, cleanup and evidence binding.
- Full Rebuild outcome is reported separately as `COMPLETE/PUBLISHED`,
  `INCOMPLETE`, `CANCELLED`, `FAILED` or `UNRESOLVED`. Processed counts,
  finished Manifest or elapsed budget alone never establish publication.
- Compare TASK-100's `217.775135s` preparation and `209.900563s`
  collection/classification/meta component only with explicit workload,
  cache/order and sampling caveats. Do not fabricate a speedup or linear ETA.
- `<=600s` remains the product target and is measured only if a complete,
  correct, atomically published rebuild is actually evidenced. The 750s budget is
  a stop boundary, not an acceptance threshold.
- Independent Verifier performs one read-only review after the stable result;
  it does not rerun, repair or broaden the operational scope.

## Result

### Coder Result — resdb.coder.deep — 2026-10-15 — release/install and readiness first-failure

- Functional verdict: **BLOCKED** at the external readiness prerequisite.
  Evidence status: **PARTIAL**. The authorized local release/install stage
  passed; the single allowed readiness capture exited `1` on a named-pipe
  transport timeout. No real Index/Full Rebuild command was admitted.
- Accepted source identity was recomputed before publication as
  `bbf5322bc73397d55e935fdc0efc65b7c7341d21b5d6c073a3542f3d0cc73e6b`, matching
  TASK-101 Repair Attempt 1. No production source, schema, policy, queue,
  memory, UI, Unity or MCP files were edited.
- One workspace-local release was published exactly once:
  `dist/0.3.0-preview.1-task102-zt-20261015a/`. Publisher command was
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task102-zt-20261015a`, exit `0`.
  Package inventory is `143/143`; Runtime manifest inventory is `244` entries
  plus its manifest. `release.json` SHA-256 is
  `6984bf5fe9bbc2d6585988e29664e8728ef4fa3afa376dcad9d5237a7ae63686`;
  Runtime manifest SHA-256 is
  `de3119e24fd06e916c2057ae7825f1277623eca338d319077c00655e642a39ec`;
  `Verify-Distribution.ps1` passed and the packaged entry point is
  `UnityResDB.Sidecar.exe` (`162816` bytes).
- The same release was installed and activated exactly once with the packaged
  command
  `pwsh -NoLogo -NoProfile -NonInteractive -File <release>/package/com.rice.unity-resdb/Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot F:/work/ZT/Client -Activate`, exit `0`.
  The active pointer now selects
  `releases/task102-zt-20261015a/win-x64` and binds the same Runtime manifest
  digest; pointer SHA-256 is
  `d717d99e77343637df07475151069835d8cfb0de11d30e7a6a076176f5550880`.
  Installed launcher bytes match the release (`d256e9d0b48118754df54fb581d995563c599018c09730b7f28bbb7e8a41f637`).
  Existing release directories remained intact (`16` after install), and no
  consumer database, queue, or historical evidence was deleted or reset.
  Publisher staging was moved into the immutable release and no publisher
  staging directory or installer `.install-*` residue remains.
- The only consumer binding edits were the ResDB values in
  `F:/work/ZT/Client/Packages/manifest.json` and `packages-lock.json`.
  Before/after file hashes were respectively:
  `manifest.json` `907082d6b727920b875724a2164d854fee013fad114c939a69c15b6613238e45`
  -> `e01ad80dd2c4a74342205cce011c49063a49eb82fe7da3d631488693e9f5d59e`;
  `packages-lock.json`
  `401497c20fd637e9977e0fd98cc4ea5a6f961225aa6c3ef49b8b7cd9d0b635c0`
  -> `b757516146d782b205d357022086b4c18e5b5e5adc447ff14354dfa4280a6682`.
  The prior pointer hash was
  `b1c90cb8ebd8634de9e58e35ba3c0d949c0fc85b4a4e95270de7563fa1003015` and
  the prior active release was TASK-100; the launcher was byte-identical.
- Human handoff: User confirmed ZT reopened and Unity compiled without errors.
  One read-only readiness command was then run before any visible control:
  `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task102-20261015a/Readiness.ps1 -CaptureName readiness.json`, exit `1`.
  The immutable capture is
  `.codex-artifacts/task102-20261015a/readiness.json`, SHA-256
  `a6bb90c74b6774dd5e8bb107699f6b43a73e3da3c175b57c4d69835a3f37b1c2`.
  The four-file TASK-102 preparation/readiness evidence inventory digest is
  `9fed3e64109f88fed4b1d1046bce87771479023397d5aa3e9f3446779d638dfa`.
  It binds Unity PID `50520` with matching identity, project
  `6663851e-c6e9-434c-9e01-c28391c7d981`, instance
  `da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`,
  config `8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`,
  and profile `development_validation` v2 (configuration SHA-256
  `7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`).
  Claims and requests were both `0`.
- Readiness failed because the prior Service owner PID `45344` was absent,
  `service_ready=false`, and the exact project pipe status request timed out
  with no response. The capture preserves the original timeout error; no
  Retry Service, recovery, Initialize, control submission, MCP reconnect,
  process termination or second readiness attempt was made.
- Observer state: **NOT RUN / NOT ARMED**. No `command_id`, `job_id`, Worker
  launch/PID, lifecycle claim, deadline, timing, counts, memory receipt,
  terminal result, publication, acknowledgement, claim closure, or staging
  cleanup exists for TASK-102. The explicit `750000ms` budget and `600000ms`
  target remain planned only; no deadline was bound. No Start/First Full Index
  click or equivalent command was submitted.
- NOT RUN: real ZT Service readiness after recovery, one representative
  First Full Index/Full Rebuild, preparation/candidate/route/memory timings,
  publication or active generation, Worker exit, terminal cleanup, TASK-100
  comparison, Unity/MCP/device/query acceptance, Verifier review, and
  `<=600s` acceptance. Existing historical TASK-100 evidence remains the only
  comparison source and is not reused as a TASK-102 run.

Completed: one local release publication, inventory verification, one matching
consumer install/activation, and one preserved read-only readiness attempt;
TASK-102 stopped at the first Service/transport readiness failure without a
run or retry.
Next actor: User/Planner
Next action: decide whether to authorize a new, separately bounded readiness
recovery/measurement attempt; do not treat this Result as Full Rebuild or
performance acceptance.

### Coder Recovery Attempt 1 — readiness PASS, observer no-admission — 2026-10-15 — immutable

- This recovery attempt was explicitly authorized after one human Retry Service
  action. The already installed TASK-102 release was not rebuilt or changed.
  One read-only Readiness capture was run exactly once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task102-20261015a/Readiness.ps1 -CaptureName readiness-recovery1.json`, exit `0`.
  Capture SHA-256 is
  `50bbfec3e7ae667d8a9ba20efdd3ff7230deb7831a645b8946f51da973f66b22`.
- Readiness PASS bound Unity PID `50520`, Service PID `13008` and the installed
  `releases/task102-zt-20261015a/win-x64/UnityResDB.Sidecar.exe`; project,
  instance, config and `development_validation` profile identity matched.
  The existing named pipe returned `ok=true`, with formal project/instance/
  config binding. `claims_count=0`, `requests_count=0`,
  `unavailable_reason=active_generation_missing`, and no control mutation was
  performed.
- The observer was armed before any visible control at `2026-10-15T14:56:29Z`
  with `maximum_admission_polls=120`, five-second admission polling,
  30-second sample interval and `no_control_mutations=true`.
  The human handoff requested exactly one visible First Full Index with an
  explicit `750000ms` stop budget. No claim appeared during the bounded
  ten-minute admission window; the observer wrote
  `.codex-artifacts/task102-20261015a/observer-no-admission.json` at
  `2026-10-15T15:06:24.944Z`, state `no_command_observed`,
  `no_run_started_by_agent=true`, and exited without samples or a command.
- Recovery evidence inventory (seven files, including both immutable
  readiness captures and the observer no-admission receipt) has digest
  `d146dc8bba1deead9906a8300f5197fde2c40eacd6cc0a372100a50333bb6519`.
- No `command_id`, `job_id`, Worker launch/PID, lifecycle claim, deadline,
  timing, candidate/route/memory receipt, terminal result, publication,
  acknowledgement, claim closure or staging cleanup exists for TASK-102.
  The `750000ms` budget and `600000ms` target were never bound to a command.
  No Start/First Full Index click or equivalent command was submitted by the
  agent, and no observer retry or recovery action was made.
- NOT RUN: real First Full Index/Full Rebuild, preparation/candidate/route/
  memory timings, Worker exit, terminal/publication/cleanup evidence,
  TASK-100 comparison, Unity/MCP/device/query acceptance, Verifier review and
  `<=600s` acceptance. Prior release/install Result and first readiness failure
  remain immutable history.

Completed: one authorized readiness recovery PASS and one bounded observer
arming attempt that observed no human command; TASK-102 stopped without a run
or retry after the no-admission boundary.
Next actor: User/Planner
Next action: decide whether a new, separately bounded observer/Start attempt is
authorized; do not treat this recovery as a Full Rebuild or performance result.

### Coder Run Result — resdb.coder.deep — 2026-10-15 — one human run terminal

- Functional verdict: **PASS** for the installed release identity, single-run
  attribution, terminal/lifecycle integrity and diagnostic receipts. Evidence
  status: **WARNING** because the original observer had already ended with
  `no_command_observed` before the later human click; the run's authoritative
  receipts remain complete, while no periodic `sample-*.json` observer files
  exist for this late admission. Memory evidence is also explicitly partial.
- Human submitted exactly one existing First Full Index command after the
  successful recovery readiness handoff. The immutable claim binds
  `command_id=3c0e9fa6-6cbe-4b78-b5db-d23ae5628177`,
  `job_id=job-3c0e9fa66cbe4b78b5dbd23ae5628177`,
  `worker_launch_id=6d691cd6-5718-497a-aad8-0bccf4773248`, Worker PID
  `30864`, Service PID `13008`, project/instance/config identities from the
  prior readiness PASS, and `stop_budget_milliseconds=750000`. Admission was
  `2026-10-15T15:33:44Z`; the handoff deadline is Unix ms `1792079174000`
  (`2026-10-15T15:46:14Z`). Claim, lifecycle, handoff, result, ack and timing
  digests agree; successful Worker launch count is `1`, maximum concurrent
  Workers is `1`, and duplicate launch rejection is false.
- The observer armed before this human click had already reached its bounded
  ten-minute no-admission exit at `2026-10-15T15:06:24.944Z`; the prior
  `observer-no-admission.json` remains immutable history. No second observer
  process or control command was started. During the active run, only bounded
  read-only status/process reads were performed; no Start, Cancel, retry,
  termination, MCP reconnect or configuration mutation was issued.
- Terminal result is `full_rebuild_result_v4`, `outcome=cancelled`,
  `reason=stop_budget_expired`, `published=false`, `active_generation_before`
  and `active_generation_after` both empty, `processed_records=65981` of
  `133989`, `identity_count=65982`, `fact_count=1232542`, `database_bytes=0`,
  and `elapsed_milliseconds=749739`. The initiating attribution is the
  explicit deadline in `stage=parsing_provider`; no exception or secondary
  error was recorded. Worker cancellation was at `749499ms` in
  `building_candidate`; Service cancellation was at `749841ms` in
  `worker_wait`. This is an incomplete Full Rebuild, not a publication or
  `<=600s` acceptance.
- Lifecycle/ack convergence completed: ack disposition is `cancelled` at
  `2026-10-15T15:46:15Z`, claim is retired, Worker status is `cancelled`, and
  Service status is `idle` with `command_completion=completed` and
  `command_publication=not_published`. Both worker `fast-staging` and
  `staging` directories are empty after terminal cleanup. The Service owner
  remains an active idle process under the open Editor lifecycle; this is not
  an unresolved Worker or claim cleanup state.
- Worker timing is valid. Worker total is `7498283285` ticks at 10 MHz;
  `bootstrap_recovery=807774` ticks, `manifest_baseline=479314980` ticks,
  `candidate_build=7018157623` ticks (entered, incomplete),
  `candidate_validation/publication` unentered, and terminal cleanup `2908`
  ticks. Job timing records `worker_wait=7508047225` ticks and terminal
  convergence `1667660` ticks. These nested intervals are not summed as wall
  time.
- Candidate-cost v3 is bound and `partial=true`. Manifest preparation v1 is
  complete for one Publish invocation: total `173878288us` (`173.878288s`),
  collection/classification/meta `163225597us` (`163.225597s`,
  `133989` observations), sorting/persistence `9839279us` (`9.839279s`),
  and readback validation `813412us` (`0.813412s`). Components partition the
  preparation ticks and the total is nested in candidate build. Route totals
  are overlapping diagnostics: identity-only `8994` completed,
  `4073694us`; ordinary YAML `56988` entered / `56987` completed,
  `484975923us` and marked partial. Large-YAML v4 and deferred-large-YAML
  routes were zero in this partial terminal.
- Memory evidence is `resdb-memory-incident-evidence-v1`, `status=partial`,
  with `374` samples and `2` unavailable observations. The result's sampled
  process-lifetime peak is `540741632` bytes; the memory receipt's Worker
  working-set peak is `531566592` bytes and Worker private peak is
  `574062592` bytes. These are distinct sampled/process metrics and do not
  establish a continuously measured global peak. No memory-pressure stop was
  attributed; the stop was deadline-driven.
- TASK-100 comparison is diagnostic only. This run measured preparation
  `173.878288s` versus TASK-100 `217.775135s`, and collection/classification/
  meta `163.225597s` versus `209.900563s`. Workload progress, cache/order,
  timing overlap and the late observer boundary differ; no speedup or linear
  completion estimate is claimed. The product `<=600s` target is unmet because
  this run did not complete or publish.
- Immutable terminal evidence copied under
  `.codex-artifacts/task102-20261015a/` includes ack, lifecycle, handoff,
  Worker/Service timing, result, candidate-cost, memory, execution profile,
  editor session and terminal status files. The 26-file evidence inventory
  digest is `7eb107d986623ab161c22a0ea4efa44f60beed435a0237854aff1d8397ba4ba8`.
  The earlier release/install and readiness-recovery evidence remains
  immutable; no consumer data, historical release or source file was changed.
- NOT RUN: complete Full Rebuild/publication, query/device/visual acceptance,
  Unity/MCP control validation beyond the human click and read-only status,
  full regression, Verifier review, and `<=600s` acceptance. No manual Cancel
  was requested because the Worker and Service cooperatively converged at the
  configured deadline.

Completed: one human-authorized First Full Index run was observed to its
cooperative stop-budget terminal; authoritative preparation/candidate/route/
memory/terminal/publication/cleanup evidence is preserved, and the result is
separate from Full Rebuild completion.
Next actor: Verifier
Next action: perform one independent read-only review of this stable TASK-102
release/install/run evidence; do not rerun, repair or broaden the scope.

## Readiness Recovery Attempt 1 — authorized 2026-10-15

User authorized one visible `Retry Service` action and reported `Service 已就绪`.
This recovery is limited to one new read-only readiness capture against the
already installed TASK-102 release, followed by arming the existing observer if
readiness passes. It does not authorize another release/install, source change,
second Full Index run, or agent-controlled Unity action. The original readiness
failure remains immutable.

Recovery status: complete with readiness PASS but no-admission; no command or
Full Index run was observed. A new observer/Start attempt requires a separate
User/Planner authorization.

## Recovery Attempt 2 — read-only terminal receipt collection — authorized 2026-10-15

User authorized one bounded read-only Observer rearm for the already existing
command `3c0e9fa6-6cbe-4b78-b5db-d23ae5628177`. The initial status check at
`2026-10-15T16:17:02Z` found the command already terminal, so no Observer
process was armed and no Start, retry, Cancel, control submission, process
termination, MCP reconnect, or configuration mutation was performed.

- Binding is unchanged and attributable to command
  `3c0e9fa6-6cbe-4b78-b5db-d23ae5628177`, job
  `job-3c0e9fa66cbe4b78b5dbd23ae5628177`, and Worker launch
  `6d691cd6-5718-497a-aad8-0bccf4773248`.
- The immutable terminal result remains `outcome=cancelled` with
  `reason=stop_budget_expired`, `published=false`, empty active generations,
  `65981/133989` processed records, and `database_bytes=0`.
- Terminal lifecycle and acknowledgement remain converged at
  `2026-10-15T15:46:15Z`; Service status is `idle` with
  `command_completion=completed` and `command_publication=not_published`;
  Worker phase is `cancelled`, Worker PID `30864` is absent, and Service PID
  `13008` remains the idle owner. No second run or observer sample window
  exists.
- Existing receipt hashes were rechecked: terminal result
  `c1cf902471cfa2430e678732d4dbf189fd72bcf8c77b20029ed2238f424f183e`,
  lifecycle `6ecdb833d98a3535481b5046cc9dddd54166df6ce42ff6100a6e96ec50532a6c`,
  acknowledgement `6525765bfde716f69d54f52e66af7d73f3e16258817c12e733c609494be6509e`,
  and the supporting timing/cost/memory/admission receipts are recorded in
  `.codex-artifacts/task102-20261015a/observer-recovery2-terminal.json`.
- The prior `observer-no-admission.json` remains preserved and is not
  reinterpreted as a sample. This attempt adds no periodic samples and does
  not repair the late-admission caveat.

Functional/diagnostic verdict: **PASS** for immutable terminal receipt binding
and lifecycle inspection. Evidence status: **WARNING** because the Observer
was already past its original admission window and memory evidence remains
partial. Full Rebuild outcome: **CANCELLED / INCOMPLETE**. Publication,
performance, Unity/MCP/device/query, and `<=600s` acceptance remain **NOT RUN**.

Completed: one authorized read-only terminal check and receipt revalidation;
no new run or control mutation. Next actor: Verifier. Next action: perform one
independent read-only review only; do not rerun, repair, cancel, or broaden
the scope.

### Verifier Result — resdb.verifier.deep — 2026-10-16 — immutable

- Diagnostic verdict: **PASS** with **Evidence status: WARNING**. No
  BLOCKER/FOLLOW-UP finding was identified within the declared release,
  install, single-run, terminal and diagnostic scope.
- Full Rebuild outcome: **CANCELLED / INCOMPLETE**. The command was
  `3c0e9fa6-6cbe-4b78-b5db-d23ae5628177`, job
  `job-3c0e9fa66cbe4b78b5dbd23ae5628177`, and Worker launch
  `6d691cd6-5718-497a-aad8-0bccf4773248`. It processed `65981/133989`,
  had `elapsed=749739ms`, `published=false`, and had no active generation before
  or after. The stop reason was `stop_budget_expired`, not memory pressure.
- Lifecycle and cleanup converge: acknowledgement completed, claim retired,
  Worker exited, Service is idle, and staging roots are empty. No lingering
  Worker or claim remains. The release inventory is `143/143` Package and
  `244/244` Runtime; runtime manifest digest matches the active pointer.
- Preparation is attributable for this run: total `173.878288s`,
  collection/classification/meta `163.225597s`, sorting/persistence
  `9.839279s`, readback `0.813412s`. Candidate cost is partial and these
  intervals are nested; route totals are not summed as wall time.
- Memory evidence is partial (`374` samples, `2` unavailable). Process/result,
  Worker working-set and Worker private peaks remain distinct sampled metrics;
  no continuous global peak is claimed.
- The late command admission occurred after the first observer's immutable
  no-admission receipt. No periodic sample files exist for this command, so the
  authoritative lifecycle/timing/result receipts are valid but observer sampling
  is explicitly limited. TASK-100 comparison remains diagnostic only; no speedup,
  ETA, complete publication or `<=600s` acceptance is claimed.
- NOT RUN: complete Full Rebuild/publication, query/device/visual acceptance,
  full regression, and any second operational run. The Verifier did not rerun,
  repair, cancel or broaden the scope.

Completed: TASK-102 release/install, one human-authorized run, terminal evidence
and independent read-only review. Next actor: User/Planner. Next action: decide
whether to plan another separately authorized run for complete publication; no
rerun is implied by this diagnostic PASS.
