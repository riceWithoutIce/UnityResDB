# TASK-108: Preparation and Writer operational acceptance

## Status

DOING — the authorized release/install and single-run review chain is finished;
complete-index acceptance remains INCONCLUSIVE / PARTIAL, <=600s NOT MET.
No operation is active and no further run is authorized. User confirmed
`ZT 已关闭` before installation; current outcome is recorded below.

- Parent task: `TASK-107`; compares the immutable TASK-106 operational result.
- Consumer: `F:\work\ZT\Client`.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, including section 5.6;
  current coverage, exclusions, large-YAML deferral and publication semantics.
- Authorization: User agreed on 2026-10-16 to the combined release/install,
  one 750-second ZT run and independent read-only review. Human owns Unity
  close/reopen, Start and any manual Cancel. No Git publication is included.
- Active actor: User/Planner for disposition; Coder and Verifier both stopped.
- Latest outcome: bounded delivery/diagnostic lifecycle PASS / WARNING, no
  actionable findings; automatic budget cancellation, no published index.
- Planning checkout: `codex/resdb-development`, HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`. Preserve inherited dirty state;
  HEAD, staging and availability of Git are not product admission gates.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: source/release/consumer identity, protected data,
  single-command observation, publication, cancellation and performance
  attribution cross existing module and operational boundaries.
- One grant covers both serial roles. Parent waits, relays human handoffs and
  persists Verifier's report; it does not review or redirect an executing Coder.

## Objective

Deliver accepted TASK-107 preparation ownership and bounded consumer-side Writer
collection together as one local release and observe one real ZT Full Rebuild.
Determine preparation and Writer effects separately, overall progress/memory,
complete-index publication and the independent `<=600s` product target. A
750-second cancelled run provides diagnostics, not full-index acceptance.

## Frozen source and comparison

- TASK-107 Attempt 4 source snapshot:
  `53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`.
- Accepted source/generated run: `20261016T135205799Z`; primary 22/22 (12
  Manifest, 10 Writer), ordinary/V4 adjacent 9/9, independent PASS / COMPLETE.
  Do not repeat its source acceptance selector or audit.
- Reuse the existing runner's complete source-identity definition before and
  after publishing. Stop on drift; a Git commit is not the source identity.
- TASK-106 baseline: preparation 187.876636s, collection/classification/meta
  179.989493s, Writer 155.935496s and 64389/133989 processed at budget stop,
  without index publication. Its evidence remains immutable and task incomplete.
- Counters are nested/parallel; do not add durations or equate fewer commits
  with speedup. Partial runs, order, resource bytes, caches and machine load
  limit comparisons. Bounded samples do not prove a continuous memory peak.

## Scope

- One workspace-local release under
  `G:/RiceProgram/UnityResDB-clean/dist/<version>-<release-id>/`, using the
  existing guarded publisher/distribution verification and Runtime installer.
- Only selected ResDB references in consumer `Packages/manifest.json` and
  `Packages/packages-lock.json`, plus matching project-local Runtime install
  and active pointer. Preserve exact pre-change backups and unrelated values.
- Task-local administrative evidence/scripts under one new
  `.codex-artifacts/task108-<unique-id>/` root and this card/roadmap.
- Reuse TASK-106's accepted admission and live observer mechanisms, inspecting
  their direct parameters before use. Adapt only task/release/evidence paths
  and expected identities, retaining provenance and bounded behavior; no new
  collector framework or implementation/validation-policy repair.
- One human-started Full Rebuild, 750000ms stop budget, followed by terminal,
  acknowledgement, Worker exit, cleanup and independent frozen evidence review.

## Constraints

- Before installation require current human closed-project confirmation and
  attributable target-owned operation/lease/process checks. Do not manufacture
  admission by killing processes. Preserve older releases, settings, published
  generations, queue/history, project resources and FixtureProject/local Codex
  state. Standard empty owned Worker roots are allowed; actual residual
  descendants are recorded by exact path and refuse admission.
- Record original commands, exits, source identities, release/package/Runtime
  inventories and installed binding. Installer owns Runtime only: change the
  two ResDB package reference literals explicitly, preserving unrelated JSON.
  Run launcher ValidateOnly from the installed project-local script, never from
  release payload and never assume working-directory changes alter script identity.
- User opens ZT and confirms clean compilation. Readiness checks use existing
  bounded status/identity mechanisms. Human Retry Service may be requested when
  needed; do not silently Initialize, reset, recover or begin indexing.
- Prepare Observer before requesting Start. Confirm it is armed and live;
  accommodate human response without consuming run budget before durable claim.
  Bind exactly one command/claim/Worker. Record numeric ClaimUtc/deadline and
  trustworthy elapsed values; do not reuse the inherited incorrect UTC conversion.
- Human starts exactly once using First Full Index/Full Rebuild and 750s budget.
  Preserve automatic product budget cancellation. If manual cancellation is
  needed, parent requests the human action. Unavailable Cancel, abnormal exit
  or unresolved cleanup returns to User; no forced process termination.
- Use current memory, concurrency, queue, batching and coverage policies. Do not
  tune parameters, implement large YAML, add per-resource logging/timers or
  expand diagnostics. Missing noncritical samples are explicit limitations.
- No direct enumeration/reading of Assets, resource bodies, private Dataset or
  SQL by agents. The one authorized product run may read its existing declared
  scope normally. Administrative settings/status/receipt/metrics are permitted.
- No Unity/MCP/BatchMode launch, automated clicks/index command, MCP repair or
  configuration, persistent User/Machine environment/PATH registration, AIServer
  Memory/Wiki, broad regression, source/UI/schema/route changes, queue/database
  reset, historical cleanup, Git stage/commit/push or remote publication.
- An unavailable Unity MCP blocks only a required MCP operation; bounded
  existing status checks may establish ResDB readiness without an MCP version
  gate. Unrelated CodeDB activity is not a blanket admission blocker; record
  it only if observed abnormal load materially affects interpretation.

## Non-goals

- New optimization, instrumenting code, UI work or compatibility migrations.
- A second real run, performance matrix or unlimited retries.
- Claiming real performance from generated tests, or complete publication from
  Manifest/progress counters. TASK-106 history is not retroactively passed.

## Acceptance Criteria

- [ ] Release source before/after matches TASK-107; Package/Runtime inventory,
  provenance and installed consumer binding agree, with protected data preserved.
- [ ] Current human closed/reopen/clean-compilation/readiness handoffs and one
  Observer-armed-before-Start command/claim are attributable.
- [ ] Retain preparation spans, progress/bytes/rates, candidate wall time,
  ordinary Provider/Bridge, Writer operations/batches/database commits and
  memory observations using their existing distinct meanings.
- [ ] Retain initiating error, terminal result, publication/active generation,
  ack, Worker exit and cleanup. Successful Full Rebuild requires published
  index plus command closure; published-but-unfinished is explicitly distinguished.
- [ ] Compare preparation and Writer independently against TASK-106, with
  workload/sample limitations; report complete-index and <=600s separately.
- [ ] Independent read-only Verifier reviews the stable operational evidence
  once without rerun, new suite or Coder contact; parent archives the report.

## Gate Classification

- Functional hard gates: wrong source/release binding, duplicate command,
  protected data/publication drift, incorrect terminal/cleanup or false completion.
- External prerequisites: closed consumer for installation; human reopen,
  clean compilation and Start/Cancel. They block only the relevant operation.
- Evidence/operational warnings: unavailable noncritical samples, budget stop,
  incomplete rebuild or missing <=600s target. Runtime risk is judged from
  available evidence; proving <=600s beforehand is not an admission gate.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.
- Full Rebuild outcome and performance target are separate fields. A valid
  cancelled diagnostic run is not a complete-index/performance PASS.

## Verification

- Publish once using existing guarded entry:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId <task108-unique-id>`.
  Inspect supported mode and prerequisites first; no speculative offline call
  followed by online retry. Retain complete publish/build output.
- Existing `Verify-Distribution.ps1 -RuntimeRoot <release>/runtime/win-x64
  -ExpectedVersion <version>` and packaged
  `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release>
  -ProjectRoot F:/work/ZT/Client -Activate`, once at the closed-project gate.
- Existing installed `F:/work/ZT/Client/Library/ResDB/runtime/Start-UnityResDBMcp.ps1
  -ProjectRoot F:/work/ZT/Client -ValidateOnly` for read-only launcher validation.
- Directly reuse accepted TASK-106 admission wrapper and
  `.codex-artifacts/task106-live-20261016a/{Readiness.ps1,Observer.Common.ps1,Observe.ps1,Capture-Terminal.ps1}`
  with new task-local bindings. Record exact commands/parameters in Result.
- Release preparation expected <=10 minutes; notify if exceeded and do not
  silently expand work. Run explicitly allows 750s plus the existing observer's
  bounded terminal/cleanup grace; record its exact bound before Start.
- One publish/install attempt and one real run. First publication/install,
  source drift, ownership, evidence, cleanup or timeout failure stops PARTIAL;
  no code repair, second observer/rearm, retry or replacement run automatically.
- Verifier admission: sole Coder stopped, stable attributable Result and retained
  evidence sufficient to assess declared criteria. Incomplete index at budget
  cancellation may admit diagnostic review; an unclosed active operation must
  be reported immediately instead of called complete.
- Adjacent review: release/source/consumer and terminal/cleanup bindings only;
  no additional suite, rebuild or operational replay.

## Result

Coder appends immutable Attempt Result with exact changed files/actions,
source/release/run identities, commands/exits, human handoffs, workload/phase/
Writer/memory evidence, publication and terminal/cleanup, original errors,
NOT RUN, functional/evidence verdicts, complete-index outcome, <=600s outcome
and next_handoff (owner/action/gate/dispatch_status). Verifier returns one
consolidated report for parent to persist. Preserve all earlier evidence.

## Next

- Actor: User/Planner.
- Action: discuss the retained preparation/Writer/queue/Bridge measurements and
  decide the next bounded performance or complete-index acceptance scope.
- Gate: the authorized serial chain is complete; no rerun, rearm, tuning,
  implementation repair or Git publication is authorized by this result.

### Immutable Coder Attempt Result — 2026-10-16 — one local release and diagnostic run

Actor: `resdb.coder.deep`, sole operational writer, `gpt-6.1-sol` / `high`,
subagent; no delegation. Functional verdict: **PASS for the bounded release,
installation, one-command cancellation lifecycle and cleanup**. Evidence status:
**WARNING**; complete-index acceptance remains **PARTIAL / INCOMPLETE**.
Full Rebuild outcome: **CANCELLED / NOT PUBLISHED**. Independent `<=600s` target:
**NOT MET**. This diagnostic result does not complete the product index or claim
an overall speedup. Independent review remains pending.

One publish/install attempt and one Observer/run were performed. No initiating
publication, installation, identity, ownership, evidence or cleanup failure
occurred. The run's authoritative initiating reason is `stop_budget_expired`,
classification `timeout`, stage `parsing_provider`, summary
`The operation reached its explicit deadline.` Secondary attribution is empty.
Automatic product budget cancellation is retained, not converted to success.

**Release and protected-state evidence**

Task-local root: `.codex-artifacts/task108-zt-20261016a/`. Existing guarded
TASK-104 `Stage.ps1`, accepted TASK-106 Attempt 5 `Admission.ps1`, and TASK-106
live Observer scripts were reused with current task/source/release/backup
bindings. Their old scripts, receipts and Results remain immutable. The observer
metadata decoder additionally uses `ConvertFrom-Json -DateKind String`, as
required to avoid the inherited UTC conversion error; numeric claim/deadline
checks independently agree. No collector framework or product policy was changed.

- Accepted code source digest before publication, after publication, at installed
  admission and after the run is
  `53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`,
  using the existing runner's complete **338-file** source definition.
  Full before/after inputs are retained in `accepted-source.json`,
  `source-after-publication.json`, admission receipts and `final-state.json`.
- Release `0.3.0-preview.1-task108-zt-20261016a`, RID `win-x64`, under `dist/`;
  publisher ran from `14:26:30.0318279Z` to `14:27:37.7675759Z` (about68s).
  Package **143/143**, release Runtime **244/244** and installed Runtime
  **244/244** length/hash assertions passed. Release manifest SHA-256:
  `b3edefaa6251b7b7d21f7d9692a350136713b8a7c773768a5317a07c19cb31c8`.
  Runtime manifest SHA-256:
  `0a44536ad821215f494a69b678cad7f3915b7829dc1a2da3ac2e3c0e6aad4eea`.
- Installed pointer selects `releases/task108-zt-20261016a/win-x64`, SHA-256
  `e7aa1ae202f270407fa8fb364bfb2f4eff7cb9d88298a75069fe753dd6e70622`.
  Installed `UnityResDB.ProjectService.Poc.dll` length3072000, SHA-256
  `fbee2bf31fe1b1a45afcbb26062945cf9c3f92db63f632024a7b017bec4c1e2a`.
  Installer owner is `unity-resdb-release-installer`; installed launcher matches
  the packaged launcher, and its installed-path `-ValidateOnly` exited0.
- Current human `ZT 已关闭` confirmation preceded the target-owned baseline
  checks. Matching Unity/Sidecar processes, claims and requests were0; owner
  lease and Service were stopped, prior command completed. Both exact Worker
  roots `staging` and `fast-staging` were non-reparse, empty owned roots.
  Guarded installation captured a fresh closed-target observation and exact
  before-install copies of Package manifest, lock, pointer, launcher and settings.
- Runtime install ran `14:28:15.6630642Z`–`14:28:18.9232987Z`. Only the two ResDB
  reference literals in consumer `Packages/manifest.json` and
  `Packages/packages-lock.json` changed from TASK-106 to TASK-108 using
  `apply_patch`; parsed dependency-only checks passed. Final hashes:
  manifest `96170f45afa8be738803be435317b7ef99c98e7841a8e98631c841b01467307a`,
  lock `e54e1210bce0a22b49d399d4e35a42ac99b4c1ede3cd828c6b06c427c17e3d7d`.
  Human reopen/run did not change them or the selected Runtime pointer.
- Before/after administrative preservation passed: settings, existing active
  generation absence, observed consumer administrative files and inherited
  dirty-file digests unchanged; metadata for **18** older installed Runtime
  releases and **19** older distribution releases unchanged. Previously selected
  TASK-106 installed Runtime full file inventory also remained valid. This is
  not a body-level hash audit of all historical releases, queue/history or
  databases; no such broad scan or cleanup occurred. No published generation
  existed before or after. Persistent User/Machine environment snapshots matched
  across guarded publication, installation and admissions.

Exact operational entries, all exit **0**, in sequence (root abbreviations above):

1. `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task108-zt-20261016a/Baseline-Admission.ps1`.
2. Same shell flags, `-File .codex-artifacts/task108-zt-20261016a/Stage.ps1 -Stage Publish`;
   invokes `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task108-zt-20261016a` once,
   default online locked restore, self-contained Release/win-x64 Production
   publish and staged distribution verification. Complete output is retained in
   `publish-output.log`; generated build/toolchain output remains under
   `.codex-artifacts/local-release/task108-zt-20261016a/`.
3. Same flags, `-File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Verify-Distribution.ps1 -RuntimeRoot G:/RiceProgram/UnityResDB-clean/dist/0.3.0-preview.1-task108-zt-20261016a/runtime/win-x64 -ExpectedVersion 0.3.0-preview.1`.
   SQLite raw/query version3.53.3, native hash
   `b7385d722c83fb52142a00477a726723745916d22a555711ee89834c1111fb2e`.
4. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Preserve-Administrative-State.ps1 -Stage BeforeInstall`.
5. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Stage.ps1 -Stage Install`;
   invokes packaged `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot G:/RiceProgram/UnityResDB-clean/dist/0.3.0-preview.1-task108-zt-20261016a -ProjectRoot F:/work/ZT/Client -Activate` once.
   Full output is retained in `install-output.log`; reference literals changed
   only after exact backups and installer success.
6. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Admission.ps1`;
   includes installed `F:/work/ZT/Client/Library/ResDB/runtime/Start-UnityResDBMcp.ps1 -ProjectRoot F:/work/ZT/Client -ValidateOnly` once.
7. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Preserve-Administrative-State.ps1 -Stage AfterInstall`.
8. After human reopen/clean-compilation/Retry, same flags,
   `-File .codex-artifacts/task108-zt-20261016a/Readiness.ps1 -CaptureName readiness-post-human-retry.json`.
9. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Observe.ps1`, once with default bounds.
10. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Capture-Terminal.ps1`, once after Observer closure.
11. Same flags, `-File .codex-artifacts/task108-zt-20261016a/Capture-Final-State.ps1`;
    source identity and stable terminal/consumer/settings/launcher checks only.

Admission/readiness compact console projections selected properties directly
from OrderedDictionary values and printed null fields; their durable full JSON
receipts contain the actual PASS identities and are authoritative. No check was
rerun to replace console output. Baseline admission also validated the previously
installed TASK-106 launcher; installed admission validated the new TASK-108
launcher. Inherited admission `not_run`/handoff prose is scoped to those individual
closed-target checks; this TASK-108 Result and human ledger describe the later
authorized operations. PowerShell parsing reported0 errors before
readiness. No `-Offline`, `-Initial`, release-payload launcher or second publisher
was invoked.

**Human handoffs, one claim and terminal convergence**

The parent relayed human opening/compiling, then `没有报错，已点击 retryservice`.
The screenshot showed target ZT, ready/query transport confirmed, Initialized,
Idle and no first index. Readiness at `14:37:54.8231516Z` matched Unity PID44740,
Service PID13868 from the installed TASK-108 release, active owner lease and
project/instance/config binding. Claims/requests were0; matching named-pipe
read-only `status` returned `ok=true`. `available=false` with
`active_generation_missing` reflects no index, not transport failure.
Execution profile remained `development_validation` v2, epoch1, configuration
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`.

Durable Observer armed receipt `14:38:20.3348265Z` and live stdout/process were
confirmed to parent before requesting human Start. Bounds were disclosed:
120 admission polls every5s (~595s maximum waiting),30 samples every30s,
750000ms product budget, then30000ms closure grace checked at the next sample
(up to another30s detection latency). No run budget elapsed before claim.
Human then confirmed `已设为 750 秒并点击一次`.

- Command `61b0351d-5756-42fe-8aa9-e6610aad9753`;
  job `job-61b0351d575642fe8aa9e6610aad9753`;
  `full_rebuild_v2`, `unity_window` authority.
- ClaimUtc `2026-10-16T14:42:35Z`, numeric **1792161755000**;
  deadline **1792162505000**, `14:55:05Z`, exactly+750000ms.
  Claim SHA-256 `19c21f469d5a904d5fe2b5a838246dc205ddb95a1dc73fd8e08e2f1370748ca3`.
  First sample elapsed5777ms/remaining744223ms. Raw and independently normalized
  sample elapsed values agree; no inherited local-time shift was used.
- One Worker PID71740, launch `8f3a1328-df59-45cf-9f1c-dc4bf869f0c2`;
  successful launch count1, maximum concurrent Workers1; all samples have no
  binding warning. Final result's request-binding `source_identity`
  `2e0368c50850853e3bebc32e6c38ba0faf737da6d697db4bc6307d829e293c7c`
  is distinct from the code source-snapshot digest.
- Ack and lifecycle completed `14:55:05Z`, disposition/terminal `cancelled`.
  Result hash `18444eefc83e5208c7cca6e4ec40ea1d0e29c2dd96a9d882f27d109245f4bae1`;
  ack hash `3d4ec5d2be6da460303627646d61f935c637fbeaf9a1e04a60c330fb66a5ce10`;
  lifecycle hash `e42bece050e1c11f3cfc68e1d75b2b7273337b650d8f88c58c23dbd4f73ed187`.
  All15 terminal identity/digest/budget/launch assertions passed.
- Service job timing **749.8118227s**, Worker timing **749.1704847s**,
  Worker result749131ms; partial candidate phase **709.9992804s**.
  First Worker cancellation `run_budget_expired`,748910ms, `building_candidate`;
  Service cancellation same source,749220ms, `worker_wait`. These clocks have
  different origins. Observer sample26 at `14:55:23.9648582Z`,768.964s since
  numeric claim, is terminal detection latency rather than job duration.
- Final claim and requests absent, Worker exited, standard Worker staging and
  fast-staging roots empty, Service idle, command completed/not_published.
  No manual Cancel or process termination. Candidate validation/publication
  were unentered; `published=false`, database_bytes0, no active generation
  before/after, `first_full_complete=false`. Candidate generation ID alone is
  not a published index.

**Preparation, Writer, workload and memory**

Retained `comparison.json` binds both existing terminal cost receipts and the
current26 samples; it records interval record rates without extrapolation.
Same manifest count133989 does not make the two partial payloads identical.

| Existing measured field | TASK-106 | TASK-108 |
| --- | ---: | ---: |
| Completed preparation total, s | 187.876636 | 157.058752 |
| Collection/classification/meta, s | 179.989493 | 151.049072 |
| Sorting/persistence excluding collection, s | 6.971089 | 5.307579 |
| Readback validation, s | 0.916053 | 0.702100 |
| Writer operations / inclusive s | 287829 /155.935496 | 303529 /87.367493 |
| Database commits / inclusive s | 58071 /27.246814 | 9491 /13.256282 |
| Aggregator queue wait count / inclusive s | 737 /3.322608 | 7990 /46.920490 |
| Ordinary Provider core, s | 393.708444 | 455.431846 |
| Bridge publication / synchronous wait, s | 5.058508 /2.016165 | 32.633663 /30.045426 |
| Identity/meta finalization, s | 7.857482 | 13.858082 |
| Processed / total at cancellation | 64389 /133989 | 70427 /133989 |
| Ordinary declared source bytes | 5815040188 | 8223891188 |

Observed preparation decreased30.817884s; collection decreased28.940421s.
Writer inclusive work and commits decreased while queue/Bridge waiting increased.
These are separate diagnostic observations, not causal or overall speedup proof.
Provider/Bridge/Writer, collection waits and transactions overlap or nest; do
not sum them as wall time or equate fewer commits with performance acceptance.

Current Writer diagnostics:9491 committed batches,303529 operations (mean31.981,
range14–32);9481 batches contain17–32 operations and10 contain9–16.
Declared batch work total742956573 bytes, maximum4174807 bytes; configured fill
window0us. Collection waits112292 /503.287429 inclusive seconds are distinct
from Writer execution87.367493s, transaction0.750966s, commit13.256282s and
queue wait46.920490s. Producer `writer_ownership.enabled=false`, published
producer batches0; queue high-water16 logical messages /3439079 bytes and
in-flight high-water32 /4453372 bytes retain their different scopes.

Final progress **70427/133989 (52.56%)**,70428 identities and1263661 facts
(unpublished partial work). Ordinary YAML entered59023/completed59022, source
read diagnostic8223313311 bytes /20.128709 inclusive seconds; ordinary declared
source bytes8223891188, meta10957111. Identity-only records11405, meta40429901
bytes; large-YAML V4/deferred routes were unentered in this partial traversal,
not evidence that the manifest contains none. Parser/Provider inclusive
512.495820s is distinct from Provider core455.431846s. Aggregator publications
303548 exceed executed Writer operations by19 at cancellation; no full drain
or publication is claimed. Counters do not expose byte-rate telemetry; byte
totals and sampled processed-record rates are retained without invented values.
Resource order, bytes, caches and machine load limit TASK-106 comparison.

Observer retained26 samples with0 administrative read errors. Sampled
working-set/private peaks: Unity4582338560/4281290752 bytes;
Service67956736/31313920; Worker332787712/289067008 (25 live Worker samples).
Reported Worker process-lifetime working-set peak537530368 bytes differs from
these sampled peaks. Existing internal memory evidence retained374 samples,
status `partial/unavailable_observations`, unavailable_count2 (Worker not bound
at admission and exited/unavailable after terminal). Its observed Worker
working-set/private peaks528052224/535474176 bytes, Unity4583620608/4397801472,
Service74166272/35598336; minimum available physical7485587456 bytes, remaining
commit15179673600. Observer minima are separately7547473920/15036489728.
Existing2GiB Worker budget and available-memory policy unchanged; no memory
pressure cancellation was recorded. Neither stream proves a continuous peak.

Changed actions/files: new workspace release and its publisher-generated local
build output; only selected consumer Package/lock literals plus new project-local
Runtime release/active pointer and installer-managed launcher; new task-local
scripts, backups, transcripts, receipts, samples/comparison/final evidence;
this append-only Result and roadmap entry. Product sources and policies were
not edited. TASK-107 selectors22+9 were not rerun. Inherited dirty/deleted and
FixtureProject/local Codex state remained protected; no old release was removed.

**NOT RUN:** second publish/install/run/Observer/rearm, manual Cancel, source or
UI/schema/policy repair/tuning, private Dataset/resource/SQL scan, broad
regression/new selector, Unity/MCP/BatchMode launch or automated UI/index action,
Initialize/reset/recovery, queue/database cleanup, forced process termination,
persistent environment writes, AIServer/Wiki, Git add/commit/push or remote
publication. Human reopen, Retry and Start were human actions only.

Completed: single local delivery and one750s diagnostic run, with trustworthy
claim/deadline, automatic cancellation, ack, Worker exit and empty owned roots.
Next actor: independent read-only `resdb.verifier.deep` through parent.
Next action: one consolidated frozen-evidence review of release/source/consumer,
declared diagnostic comparison and terminal/cleanup bindings, without rerun.
Next handoff: owner=Verifier; gate=sole Coder stopped and stable Result/evidence;
dispatch_status=READY. Parent persists the report. Complete-index/performance
acceptance remains open for User/Planner; no further operation is authorized.

### Independent Verifier Result — 2026-10-16

- Actor/profile: `resdb.verifier.deep`, `gpt-6.1-sol/high`, independent and
  strictly read-only after the Coder stopped.
- Functional verdict: **PASS**, limited to this local delivery, single
  diagnostic command's cancellation lifecycle and cleanup. Evidence status:
  **WARNING**. No actionable findings or blockers requiring repair.
- Full Rebuild: **CANCELLED / NOT PUBLISHED**; complete-index acceptance
  **PARTIAL / INCOMPLETE**; separate `<=600s` target **NOT MET**. No overall
  speedup or complete-index correctness/publication claim is accepted.
- Independently rehashed all **70 evidence files and two documents** bound by
  `final-evidence-inventory.json`, all matched. Inventory SHA-256:
  `f19761a3e00983922142f85cc3e9cfec5630a0666b50739d5f780d18a71f5cac`.
  Its document identities bind the frozen pre-archival card/roadmap; these
  subsequent Planner status updates do not alter the frozen evidence.
- Independently recomputed all **338 source inputs** using the existing full
  definition. Current, publication before/after and terminal identities match
  TASK-107 snapshot
  `53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`.
  Prior 22+9 source acceptance was neither rerun nor promoted to real acceptance.
- Independently verified release Package **143/143** and Runtime **244/244**
  file lengths/hashes. Installed Runtime **244/244** is supported by frozen
  admission records, matching pointer/manifest/Service path and recorded
  installed-path ValidateOnly exit0. Five backup hashes match; consumer
  manifest/lock differ from backups only in the TASK-106-to-TASK-108 reference.
- Preservation records match for 50 protected repository files, seven consumer
  administrative files, 36 metadata entries for 18 older Runtime releases and
  19 older release metadata entries. This limited evidence is not an audit of
  every historical file, queue/history or database body.
- Human closed confirmation preceded installation; human reopen/clean compile/
  Retry and readiness agree on project/instance/config and installed Service.
  `status ok=true`, no claims/requests before Start; missing active generation
  correctly denotes no index. Observer armed `14:38:20.3348265Z` precedes claim
  `14:42:35Z`. Command `61b0351d-5756-42fe-8aa9-e6610aad9753`, Worker PID71740,
  launch `8f3a1328-df59-45cf-9f1c-dc4bf869f0c2` are uniquely bound.
- Independently recomputed **15/15** terminal identity/digest/Worker/budget
  assertions. Claim1792161755000 and deadline1792162505000 differ by exactly
  750000ms. All26 samples agree with normalized elapsed times. Initiating
  reason `stop_budget_expired`, classification `timeout`, stage
  `parsing_provider`, no secondary reason. Ack/lifecycle cancelled at14:55:05Z;
  Service749.8118227s and Worker749.1704847s. Last observed768.964s is detection
  latency, not work duration.
- Frozen closure shows claims/requests absent, Worker absent, both staging roots
  empty, Service idle and command completed/not_published. No manual Cancel,
  forced termination or replacement run. `published=false`, no active generation
  before/after, database_bytes0 and first_full_complete=false; a candidate ID
  was not misrepresented as a published index.
- TASK-106/TASK-108 comparison matches original receipts: preparation
  187.876636/157.058752s (observed decrease30.817884s), Writer
  155.935496/87.367493s, commits58071/9491, queue wait3.322608/46.920490s,
  Bridge synchronous wait2.016165/30.045426s, processed64389/70427 of133989.
  Declared ordinary source bytes5815040188/8223891188 differ by about2.409GB;
  traversal, caches and load are not controlled equivalents. Nested/parallel
  timers cannot be summed or fewer commits treated as overall performance PASS.
- Actual Writer9491 batches/303529 operations, maximum32 operations/4174807
  declared bytes; producer batching disabled. Nineteen more publications than
  executed operations at cancellation do not imply complete drain. Large-YAML
  routes unentered in this partial traversal do not prove their absence.
- Observer26 samples/read errors0; internal memory374 samples with two disclosed
  unavailable observations. Process-lifetime Worker WS peak537530368 bytes and
  sampled peaks have different meanings. No memory-pressure cancellation; no
  continuous peak proof.
- Core hashes confirmed: final-state
  `d3220c97076424bf303f80860bb2ae881aa7f31b7e70474ebb74d7ba6e0add1a`,
  comparison `ce2b24a31bbcd709e83f1840eb66fccf7d7efdf05701d1014267087afcbbcd9a`,
  terminal-summary `48772c99b7870ac937d54850cd5b8d69c5ef346799f19aa22379cb81478147c6`,
  release manifest `b3edefaa6251b7b7d21f7d9692a350136713b8a7c773768a5317a07c19cb31c8`,
  Runtime manifest `0a44536ad821215f494a69b678cad7f3915b7829dc1a2da3ac2e3c0e6aad4eea`.
- NOT RUN: no Coder contact, file edits, build/test/rerun, Unity/MCP launch,
  second operation, resource/SQL scan or additional suite. TASK-106 remains
  immutable/incomplete; full-index correctness/publication and representative
  overall performance remain open.

Completed: frozen TASK-108 review, no actionable findings; diagnostic PASS /
WARNING with incomplete index and unmet performance target.
next_handoff: owner=User/Planner; action=archive review and decide subsequent
scope; gate=no further operational action authorized; dispatch_status=REVIEW_COMPLETE.

### Planner receipt — 2026-10-16

Archived the independent report after both roles completed. The single
authorized operational chain is exhausted; no automatic repair, retest or new
run follows. TASK-108 remains DOING for User/Planner disposition of incomplete
full-index acceptance. TASK-107 source/generated acceptance and TASK-106's
historical result are unchanged. Next discussion uses existing measurements,
including increased queue/Bridge waiting, without implementing a new strategy
or claiming exact full-run speedup. No Git stage, commit or push was performed.
