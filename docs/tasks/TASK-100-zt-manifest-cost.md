# TASK-100: ZT Manifest preparation measurement

## Status

DONE

- Parent task: `TASK-099`
- Active actor: none; independent release/install/terminal diagnostic review
  PASS on 2026-10-15. Diagnostic task complete; Full Rebuild remains incomplete.
- Consumer: `F:\work\ZT\Client`.
- TASK-099 source/generated acceptance is PASS; no consumer closure, current
  installed identity, release or run is assumed from previous task state.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: one real-consumer diagnostic chain crosses release/install,
  process identity, nested timing, memory and terminal publication boundaries.
  Human owns Unity reopen and visible Start/Cancel actions.

## Objective

Obtain real ZT preparation measurements from the accepted TASK-099 implementation:
Manifest preparation total, collection/classification/meta parsing,
sorting/persistence and readback validation. Use the resulting evidence to rank
preparation costs and decide a later optimization; retain resource throughput
and existing memory observations as context.

Diagnostic evidence validity and Full Rebuild completion are separate outcomes.
A cancelled/failed run can provide valid partial measurements. Full Rebuild
success requires validated, atomically published index state and completed
command closure; queued work, a finished Manifest or processed-record counts
alone do not establish success.

## Scope

- Publish one immutable local Package/Runtime release under workspace
  `dist/<package-version>-<release-id>/`, containing the TASK-099 accepted snapshot
  and currently accepted UI. Choose and record the release ID at execution.
- Verify that the task-relevant source identity still matches TASK-099 frozen
  digest `1d2b9639ef2970edfeda7a65ed629cb32fce8bf6eee5bf7c593e2675d6f0b0f4`.
  Resolve relevant drift with User/Planner rather than silently publishing it.
- After confirmed ZT closure and absence of target-owned active work, install
  that same Package/Runtime. Activate its project-local Runtime pointer and
  change only the ResDB Package reference and matching lock entry, with exact
  backups/delta disclosure. Preserve all unrelated package entries and state.
- Human reopens ZT and confirms compilation without errors. Read-only identity
  and readiness checks bind the installed release, project/instance/configuration,
  execution profile, Service and eventual Worker launch.
- Human starts exactly one existing First Full Index/Full Rebuild command with
  an explicit 750000ms stop budget. Keep current scope/exclusions, v2 coverage,
  large-YAML deferral, execution/memory policy and resource limits unchanged.
- Observe that run to terminal, retain bounded receipts/status/process memory
  observations, then obtain independent read-only evidence review.

## Constraints

- Task creation does not authorize publication, installation, Unity actions or
  a real run. A later single task grant may cover Coder preparation/observation
  and subsequent Verifier; human handoffs remain prerequisites, not automatic
  agent permissions to launch Unity or click its controls.
- User controls project closure, reopening, Start and any manual Cancel. Agents
  must not launch Unity/BatchMode, click Start/Cancel, submit equivalent control
  commands, terminate processes or reconnect/reconfigure Unity MCP. Existing
  Runtime cooperative deadline and memory enforcement remain unchanged.
- Before Start, communicate the explicit budget and planned observation. Bind
  the actual durable claim admission/deadline when available; never derive a
  deadline from reply time, Service uptime or a presumed default. The observer
  must be ready before asking the human to Start.
- 600s remains the performance target. Its expiry alone does not cancel or fail
  the build. 750s is this run's explicit stop budget, not a shipped default or
  performance acceptance threshold. Notify the User that the run can exceed
  10 minutes; this card permits observation through its declared stop budget.
- If still running at the stop boundary, observe existing cooperative stopping
  and ask the human for one manual Cancel if needed. Distinguish cancellation
  request, Worker exit, result publication and command closure. If Cancel is
  unavailable or closure fails after the configured cleanup grace, record the
  unresolved state and return to User/Planner; do not force termination/recovery.
- One release/install attempt and one real run. Stop on publication/install
  failure, relevant identity drift, ownership uncertainty, unexpected protected
  changes, first terminal failure/crash/cancellation, or unusable evidence. An
  already running job is observed to its safe terminal boundary; evidence issues
  do not authorize another run, unsafe abort or source repair.
- Existing generated configuration/index/queues, historical evidence and old
  releases remain preserved. No reset, deletion, database migration, previous
  release cleanup or automatic rollback is authorized. Normal owned staging
  cleanup performed by the established build/run is permitted and recorded.
- No source or contract changes, UI simplification implementation, threshold or
  concurrency adjustment, batching/commit tuning or new timers in this task.
- Preserve current human-visible UI; TASK-098's frozen noise-reduction revision
  remains separately pending.
- Use existing guarded toolchain with process-local settings only. No User/
  Machine environment or persistent PATH writes, Git stage/commit/push, remote
  publication, AIServer Memory/Wiki, private Dataset/SQL, extra suites or runs.
- The authorized Worker may read configured resources during this one build.
  Agents inspect only bounded control/release/diagnostic evidence; no direct
  resource-content scan, Forensic Capture or unrelated project/process inventory.
- Git/staging cleanliness and advisory Unity MCP versions are not admission
  gates. Readiness uses attributable target identity and actual transport/status
  evidence; stopped coordinator/no baseline alone is not a recovery instruction.

## Acceptance Criteria

- [x] One release matches accepted source and its Package/Runtime inventories,
  version/digest binding and launcher validation before any Start.
- [x] Installation preserves old releases and consumer data, changes only the
  named binding surfaces, and starts no index. Human compile/readiness and
  actual project/instance/profile identities are recorded.
- [x] At most one run is started, with its command/job/launch/result identities
  and authoritative 750s budget/deadline bound to the same evidence set.
- [x] Candidate-cost v3 `manifest_preparation` v1 is captured with total and
  all three components, their entered/completed/count and partial states.
  Unentered/unavailable components remain explicit and do not become zero-cost
  conclusions. An interrupted preparation cannot prove the full phase's cost.
- [x] Existing Worker/Service phases, resource counts/throughput and memory
  observations distinguish intervals, nested totals, sampling and process peaks.
  No summed overlapping timings or linear completion estimate is presented as
  measured fact. Report dominant completed components only when evidence permits.
- [x] Terminal outcome/reason, publication/generation, lifecycle/ack/claim,
  Worker exit and staging cleanup are recorded, or explicitly marked unresolved.
- [x] Independent Verifier reviews the stable release/install/run evidence once;
  User receives separate diagnostic validity and Full Rebuild outcome conclusions.

## Gate Classification

- Functional hard gates: wrong target/release, unsafe installation or unauthorized
  state changes, invalid result attribution, or actual integrity/publication/
  cleanup failure. Preserve any production failure independently of diagnostic
  evidence validity.
- External prerequisites: explicit task execution grant, confirmed consumer
  closure before installation, human reopen/compile and Start/Cancel handoffs.
- Evidence warnings: absent components, partial memory, missing full-index
  completion, target/budget expiry and omitted query/full regression evidence.
  Missing measurement is PARTIAL/INCONCLUSIVE, not a fabricated attribution.
- Report: `Functional verdict: PASS | FAIL | BLOCKED | INCONCLUSIVE` and
  `Evidence status: COMPLETE | WARNING | PARTIAL | DEFERRED`; also report the
  actual Full Rebuild outcome/reason/publication separately.

## Verification

- Reuse TASK-099 frozen source/generated evidence; no restore/build/focused suite
  rerun solely to reconfirm it. Required distribution builds use the publisher.
- Publication command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId <release-id>`.
- Installation command uses the same release's packaged installer:
  `pwsh -NoLogo -NoProfile -NonInteractive -File <release-root>/package/com.rice.unity-resdb/Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release-root> -ProjectRoot F:/work/ZT/Client -Activate`.
- Validate release/installed inventories and bindings plus the installed
  launcher's existing `-ValidateOnly` entry. Record exact resolved commands,
  exits, hashes and any separately performed ResDB-only UPM reference switch.
- After human compile, perform one bounded read-only readiness capture; request
  a visible Retry/readiness action only if attributable evidence requires it.
  Do not automatically Initialize, reset or alter the execution profile.
- Operational entry: human Project Control -> existing First Full Index/Full
  Rebuild, once, explicit 750s. Observe at approximately 30s intervals with fixed
  sample limits, using existing receipt/observer primitives. Retain existing
  memory sampling; no additional high-frequency profiler or full dump.
- Bounded evidence goes under `.codex-artifacts/task100-<run-id>/` with a file
  hash inventory, preparation summary and immutable terminal copies. Preserve
  earlier TASK-098/TASK-099 evidence; no per-resource event logging.
- No adjacent test suite. Independent Verifier checks only this stable task's
  identities, installed binding, evidence consistency and declared conclusions,
  without rerunning source tests or auditing unrelated modules.

## Result

Task execution authorized on 2026-10-15; human closure/reopen/compile/Start/Cancel
handoffs remain required. Coder records source/release/install and
run identities, exact commands/exits, human handoffs, timing/memory limitations,
initiating errors, publication/cleanup state and NOT RUN. Verifier remains
read-only; parent appends the returned report. Do not overwrite prior attempts.

### Coder stage receipt — 2026-10-15 — release/install immutable

- User execution grant: "开始执行". Parent relayed current human confirmation
  "ZT 已关闭" before installation. Read-only target admission then confirmed
  no target Unity/Sidecar, no claim, prior command completed and owner stopped.
- Accepted TASK-099 source digest recomputed before/after publication:
  `1d2b9639ef2970edfeda7a65ed629cb32fce8bf6eee5bf7c593e2675d6f0b0f4`.
  No source tests/builds reran for reconfirmation; only the required publisher
  performed its normal locked restore, production publish and distribution checks.
- One release: `dist/0.3.0-preview.1-task100-manifest099-20261015a/`.
  `release.json` SHA-256:
  `025e8ab588fa948c2779bf0f47ceab20f2427e00748a943088231cfd100a3954`.
  Runtime manifest SHA-256:
  `f9f0b06253ea3b6db4df32bd2a6f2e1be6423b380f9ba487163d315eb67fe897`.
  Package inventory 143 files; Runtime inventory 244 files. Publisher exit 0.
- One packaged installer invocation with `-Activate`, exit 0. Installed inventory
  hashes match all 244 Runtime files; the installed launcher `-ValidateOnly` exits
  0 and resolves this release. Package/Runtime source inventories are validated by
  the packaged installer. Previous releases/data were not removed or reset.
- Only ResDB dependency values in `F:/work/ZT/Client/Packages/manifest.json`
  and `packages-lock.json` were switched to this Package. Unrelated parsed data
  compare equal; settings hash remains
  `845b5d2933f6fca8ba9caf47a921cbef27a9b919e03507ca020adb3c158b0c97`.
  Runtime activation pointer hash:
  `b1c90cb8ebd8634de9e58e35ba3c0d949c0fc85b4a4e95270de7563fa1003015`.
  Installer rewrote the launcher with identical bytes. Exact backups, commands,
  exit codes and hashes are retained under `.codex-artifacts/task100-20261015a/`.
  Persistent User/Machine environment snapshots compare unchanged for all stages.
- Parent relayed human reopen/compilation-without-errors confirmation. First
  bounded read-only readiness capture binds new Unity PID 45768/session open,
  unchanged formal project/instance/configuration and execution profile. Actual
  status transport timed out while old Service owner is stopped and its PID is
  absent. No pending request or claim exists. This is an external readiness
  prerequisite; an absent baseline alone was not treated as recovery evidence.
  `readiness.json` preserves that result; no Start/run has occurred for TASK-100.
- Human handoff requested via parent: one visible Retry Service, then attributable
  post-action readiness capture. Observer is prepared; Start remains gated.
  No Unity launch/control, process termination, config/profile change, private
  resource read, Git mutation, persistent environment write or automatic retry.

Completed: one local release/install/binding validation PASS; first readiness
capture preserved with transport unavailable. Observation is not started.
Next actor: User.
Next action: click Retry Service once and return the visible readiness result;
Coder then binds the live Service/transport before asking for the single Start.

### Coder stage receipt — 2026-10-15 — one-run admission immutable

- Parent relayed human successful reopen/compile confirmation, then one human
  Retry Service after the attributable stopped owner plus unavailable pipe
  evidence. Post-Retry read-only status succeeds on the existing exact target
  pipe; project, instance and configuration match. `available=false` is explained
  by `active_generation_missing`, not a transport failure. No automatic retry,
  Initialize, reset or profile adjustment was performed.
- Live Service PID 45344 / start UTC ticks `639276528137992674` runs the installed
  TASK-100 Sidecar. Unity PID 45768 / start ticks `639276525225999462` matches the
  human-open Editor session. Profile remains `development_validation:2`, epoch 1,
  hash `7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`.
  Parent then relayed human entry of 750 seconds and one First Full Index click.
  Observer was armed and polling before this click.
- Command `e1f7ac66-85d6-4aa6-b06d-b57bf36e421c`;
  job `job-e1f7ac6685d64aa6b06db57bf36e421c`;
  Worker launch `42937c4d-85e5-4bcb-9d43-e68d6d8d3769`, PID 47244,
  start ticks `639276529978407113`. Durable claim/handoff bind explicit 750000ms,
  admission `2026-10-15T09:23:17Z`, deadline Unix ms `1792056947000`
  (`2026-10-15T09:35:47Z`). First sample is approximately admission +3.4s.
- Observer copies retain the correct original claim/lifecycle/handoff fields,
  hashes and numeric deadline. Its derived `elapsed_since_admission_ms`/display
  `elapsed_s` has an 8-hour PowerShell DateTime-to-string timezone error. Those
  fields are not timing evidence. Terminal summary derives elapsed from the
  authoritative numeric deadline minus explicit budget and preserves the raw
  samples; product clocks, budget and observer process are not changed/restarted.
- Existing scope/exclusions, v2 coverage, large-YAML deferral, execution/memory
  policy and limits are carried unchanged. TASK-098 UI noise revision is excluded.
  Exactly one command/run is observed; no agent command/control was submitted.

Completed: human readiness and single run admission are attributable; bounded
observer is active. No terminal outcome is claimed at this intermediate receipt.
Next actor: Coder.
Next action: observe the same run to terminal/budget and retain stable receipts;
request human Cancel through parent only if safe cooperative closure needs it.

### Coder stage receipt — 2026-10-15 — immutable terminal evidence

- The single admitted run reached its authoritative deadline and cooperatively
  converged. Lifecycle completion is `2026-10-15T09:35:47Z`, claim retired,
  Worker exited, both owned staging roots are empty, and terminal status is idle.
  No manual Cancel or process termination was used. Observer captured 26 bounded
  fixed samples; terminal copies have no read errors. Observer's raw display
  elapsed fields retain the known timezone conversion defect; terminal evidence
  uses durable lifecycle/handoff numeric values instead.
- Run identity checks are all true: command/job/launch/result/lifecycle/ack/cost
  digests, project/instance/config, one successful Worker launch, explicit
  `750000ms`, deadline equal to `admission + budget`, claim origin equal to
  lifecycle claim time, and Worker timing/result bindings. Evidence inventory
  SHA-256: `1199e0341424fc6f2eef3b33c6cdeeda2f74187179dee6a49558d00d22488c6e`.
- Terminal outcome: `cancelled`, reason `stop_budget_expired`, published false,
  generation before/after empty, result elapsed `749190ms`, Worker cancellation
  at `748951ms` in `building_candidate`; Service cancellation at `749288ms` in
  `worker_wait`. Processed `63501/133989`; identity count `63502`; fact count
  `1196686`; database bytes 0. This is an incomplete Full Rebuild, not release
  acceptance. Publication/active-generation and first-full-complete remain false.
- Candidate-cost v3 receipt is bound and `partial=true` for candidate processing,
  but `manifest_preparation` v1 is complete: total `2177751351` ticks /
  `217775135us` (`217.775135s`); collection/classification/meta
  `2099005634` ticks / `209900563us` (`209.900563s`, 96.384% of preparation),
  count 133989; sorting/persistence `68830203` ticks / `6883020us`
  (`6.883020s`); readback validation `9915514` ticks / `991551us`
  (`0.991551s`). These four spans partition one invocation in ticks. The
  preparation total is nested in candidate build; do not add it to candidate
  or route totals. Collection iterator work is nested in sorting boundaries as
  declared by the receipt semantics.
- Existing route/operation/phase observations remain overlapping totals and are
  reported only as context. Dominant completed preparation component is
  collection/classification/meta parsing. It is a measured diagnostic result,
  not an optimization claim or representative throughput estimate. Memory
  incident evidence is `partial` with two unavailable samples; cancellation is
  budget-driven, not memory-driven. Sampled Worker lifetime peak is
  `532779008` bytes; process-lifetime and sampled peaks are kept distinct.
- Functional verdict: `PASS` for release/install/identity/terminal integrity and
  diagnostic attribution. Evidence status: `WARNING` because the real run is a
  bounded partial Full Rebuild and memory evidence is partial; no published
  generation or full-index acceptance. Actual Full Rebuild outcome: `FAIL` /
  `INCOMPLETE` due to explicit stop budget expiration, with no publication.
  Diagnostic validity: `VALID` for the completed Manifest preparation spans.
- Stable task evidence is under `.codex-artifacts/task100-20261015a/`, including
  accepted source inventory, publish/install/readiness results, observer samples,
  immutable terminal records, terminal summary and inventory. No extra run,
  source repair, query/resource-content scan, Unity control, environment write,
  Git mutation or cleanup outside established owned staging occurred.

Completed: TASK-100 Coder release/install, readiness, one-run observation and
immutable terminal evidence are complete; writer released.
Next actor: Verifier.
Next action: independent read-only review of this stable Task-100 release,
binding and terminal evidence; no rerun or repair is authorized by this Result.

### Independent Verifier Result — 2026-10-15 — immutable

Functional verdict: PASS (release/install, identity, terminal integrity and
diagnostic attribution only).
Evidence status: WARNING.
Findings: NONE; no new BLOCKER or required repair.

Parent persisted the returned read-only report after Coder released its stable
evidence. Independent checks confirmed:

- All 66 final inventory entries match length/SHA-256. Final inventory digest
  `b51fc32920ffcd100c60dea863c243f46dbef4e3b86fc210fdeccb4d560b6177`;
  summary digest `f8fead6ffbddb6706598106ca4ead3d25e844d0a8c4a5370ea5d786caa980836`.
  Historical intermediate inventories remain intact; the final inventory adds
  the derived summary evidence after the intermediate terminal receipt.
- Package 143 and Runtime 244 entries match individually. Accepted TASK-099
  provenance, publish log, installation and ValidateOnly evidence agree. Five
  exact consumer binding files have no drift. Manifest/lock parsed data outside
  the ResDB entries, settings and launcher bytes remain unchanged.
- All 26 samples bind the same command/job; lifecycle has one successful Worker
  launch. Claim/handoff/result/lifecycle/ack/cost, both timing receipts and memory
  identity/digest references agree.
- Admission `09:23:17Z`, explicit `750000ms` and deadline `09:35:47Z` agree.
  All 26 derived elapsed values can be recomputed from original observed UTC and
  numeric deadline; original sample hashes match. The raw observer +8h display
  defect is disclosed and excluded from conclusions. The last observation at
  about +767.048s does not establish cancellation delay.
- All preparation components entered/completed. Total `217.775135s`, collection/
  classification/meta `209.900563s`, sorting/persistence `6.883020s`, readback
  `0.991551s`. Component ticks add exactly; independent microsecond truncation
  causes the permitted 1us difference. Collection is `96.384081%` of completed
  preparation, supporting it as the dominant component within that interval.
  Preparation is nested in candidate timing and is not added to overlapping totals.
- Actual Full Rebuild: `cancelled / stop_budget_expired / INCOMPLETE`, processed
  `63501/133989`, not published, no active generation before/after. Worker exit,
  retired claim, completed ack/command, empty staging roots and idle Service
  agree; no outstanding safety-convergence gap was found.

Memory remains PARTIAL with two unavailable observations; cancellation evidence
is budget-driven, not memory-driven. Precise terminology: `532779008` bytes is
the observed process-lifetime peak; administrative sampled Worker working-set
maximum is `509767680` bytes; production collector sampled peak is `516419584`
bytes. None establishes a continuously measured global peak. Interval throughput
arithmetic is consistent but proves neither full-run throughput, linear ETA,
optimization benefit nor <=600s acceptance.

Verifier NOT RUN: source re-audit, restore/build/test/ValidateOnly reruns, extra
publish/install/index, query/full regression, Unity/MCP/control operations,
private resource/SQL reads, process modifications, Git mutations or file writes.

Completed: TASK-100 diagnostic chain and independent review PASS; task DONE.
Full Rebuild completion/performance acceptance remains unmet. No repair or
rerun is required to close this diagnostic task.
Next actor: User/Planner.
Next action: analyze the measured collection/classification/meta cost and align
a bounded optimization direction using existing evidence before new work.

## Next

- Actor: User/Planner.
- Action: align read-only attribution of the dominant collection/classification/
  meta component and the resulting optimization scope.
- Gate: no additional run, instrumentation, source repair, UI change or release
  follows automatically from this diagnostic result.
