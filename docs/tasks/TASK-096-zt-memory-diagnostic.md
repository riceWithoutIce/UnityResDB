# TASK-096: ZT memory diagnostic

## Status

TODO

- Parent task: `TASK-095`
- Consumer: `F:\work\ZT\Client`
- User confirmed the consumer is closed before preparation on 2026-10-14.
- This card is preparation only until the User authorizes the operational chain.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: release/install identity, cross-process evidence and a bounded
  real-consumer run require deep reasoning; human Unity actions remain explicit
  handoffs.

## Objective

Validate the TASK-095 bounded memory-incident collector in the real ZT consumer
once, using the same locally published Package and Runtime release. Capture
Unity, Service and Worker process memory/commit observations and the first
observed cancellation source without claiming that the run must complete a full
index or that it proves the historical Unity crash cause.

## Scope

- Publish the current TASK-095 source snapshot once to the workspace-local
  `dist/<package-version>-<release-id>/` layout.
- Validate and install that exact Package/Runtime release into
  `F:\work\ZT\Client`, activating only its project-local Runtime pointer and
  ResDB package reference. Preserve old releases, project identity/settings,
  existing databases, queues and historical evidence.
- Human reopens ZT and confirms Unity compilation is complete and error-free;
  read-only readiness binds the installed release, Service, project and instance.
- Human performs one visible profile/readiness action only if required by the
  installed release, then clicks the existing First Full Index/Full Rebuild
  entry exactly once. The run uses the existing Assets scope and `**/AIWork/**`
  exclusion, large-YAML deferral, v2 coverage and existing profile binding.
- Observe only the one run through terminal, retaining TASK-095 bounded
  diagnostic evidence, lifecycle/ack/result, cleanup and publication state.

## Constraints

- This task does not change source, thresholds, profile hashes, schemas,
  contracts, routes, queue semantics or UI behavior. TASK-095 and all prior
  attempts remain immutable.
- Operational target remains complete normal closure within600 seconds. The
  finite cooperative run stop remains750 seconds; it is not a success claim.
  First terminal failure, crash, timeout, cancellation, evidence mismatch or
  protected-state conflict stops the run. No retry, repair or second release.
- Coder may publish/install only after the consumer closure and exact source/
  release identity checks pass. Coder must not launch Unity, click controls,
  kill processes or alter active profile files directly. Human owns reopen,
  compilation, profile activation and the single Start/Cancel interaction.
- The same immutable release binds Package manifest, Runtime manifest, package
  reference and launcher. No source-linked Package acceptance, SDK-dependent
  consumer build, remote Git URL, HTTP bridge or Unity MCP version hard gate.
- No private/raw resource reads, Dataset/SQL, broad process inventory, crash
  dump, Full Rebuild retry, performance matrix, Unity BatchMode, environment or
  User/Machine PATH writes, Git stage/commit/push, or protected cleanup.
- Preserve old Runtime sidecars/releases, project-local state and all ignored or
  historical evidence. Installation must not initiate indexing. Existing
  consumer changes are user-owned and are never reset or cleaned automatically.
- Verifier is read-only and reviews only the stable terminal evidence for this
  run. It does not repair, rerun, contact Coder or reinterpret source/generated
  PASS as operational safety.

## Non-goals

- Completing the ZT full index, accepting <=600s performance, or proving query
  completeness/accuracy.
- Proving or disproving the historical Unity crash/OOM causal chain.
- Changing memory thresholds, adding dynamic limits, forced GC, cache/pagefile
  changes, automatic pause/resume, or process termination.
- Publishing remotely, creating a Git tag, changing user-level Codex/Unity MCP
  configuration, or migrating old generated state.

## Acceptance Criteria

- [ ] One immutable local release is published and its Package/Runtime manifests,
  hashes and version binding validate before installation.
- [ ] The exact release installs into ZT with old release/state preservation and
  project-local identity/readiness checks; no index starts during installation.
- [ ] Human confirms reopen/compile/readiness; profile and command identity match
  TASK-095 diagnostic schema and current project/instance.
- [ ] Exactly one bounded diagnostic run records bound process identities,
  physical/commit counters, Worker memory, first cancellation source and terminal
  cleanup/publication outcome, including explicit unavailable values where needed.
- [ ] A stable terminal evidence set passes independent read-only consistency
  review. This does not convert an incomplete/failed run into a product PASS.

## Gate Classification

- Functional hard gates: release identity mismatch, unsafe installation,
  project/instance drift, unauthorized publication, corrupted evidence or
  incorrect cleanup/publication state.
- External prerequisites: human ZT reopen/compile and visible control actions.
- Evidence warnings: incomplete index, elapsed target, historical crash causality,
  omitted broad regression, Unity/MCP details not required by the run.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Preflight: read-only source/release identity and closed-consumer checks.
- Publish/install: existing `Publish.ps1 -ReleaseId <id>` followed by the
  packaged `Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot
  F:\work\ZT\Client -Activate`; exact commands and exit codes are recorded.
- Readiness: one post-open read-only binding capture; no agent Unity launch or
  click. Human reports compilation and visible action results.
- Operational run: one human-started First Full Index/Full Rebuild with the
  existing 600s target and750s finite stop; observe to terminal, then one
  independent deep Verifier review. No retry.
- Expected duration: up to the declared750s run stop plus bounded setup; notify
  User before any step expected to exceed10 minutes.
- No adjacent full suite; source/generated TASK-095 evidence is reused as the
  implementation prerequisite, not rerun as operational acceptance.

## Result

Coder records release/install/readiness/run identity, exact commands, human
handoffs, evidence hashes, process/commit metrics, terminal reason, cleanup,
publication and NOT RUN limits. Verifier returns one read-only terminal review.
Prior TASK-090/095 evidence remains immutable; no commit or push is implied.

## Next

- Actor: User/Planner.
- Action: authorize the complete bounded publish/install/readiness/one-run chain,
  then Coder prepares the release while human performs the Unity handoffs.
- Gate: no operational action is authorized by task creation alone.

## Result — Coder Attempt 2026-10-14 (publish/install/readiness preparation)

Role: `resdb.coder.deep`; sole writer/operator. The User-authorized operational
chain reached only the preparation boundary. Functional verdict for this slice:
**PASS**. Evidence status: **WARNING** pending human reopen/compile and live
Service readiness. The later single diagnostic run was **NOT RUN**.

Preflight was read-only and preserved the dirty/protected checkout. The current
Package identity was `com.rice.unity-resdb` `0.3.0-preview.1`. The target
`F:\work\ZT\Client` existed with `Assets`, `Packages`, `ProjectSettings` and
`Library\ResDB`; no Unity or target Sidecar process matched the project. The
recorded Editor PID `38908` and Service-owner PID `60684` were absent. Existing
status was `service_state=idle`, `command_completion=completed`,
`worker_phase=failed`; the owner JSON retained `leaseState=active` as historical
state but no owning process was present. Claims and staging were empty/absent.

One immutable release was published with the supported script:

```text
pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1
  -ReleaseId task096-zt-20261014a
```

Publisher exit was `0`. Release root is
`G:\RiceProgram\UnityResDB-clean\dist\0.3.0-preview.1-task096-zt-20261014a`.
`release.json` SHA-256 is
`2b40590d3d6c65671b167d485935a13ec779dc195f48ade2fb7464fdfe776686`.
Package/Runtime versions both equal `0.3.0-preview.1`; Package inventory is
`141` files and Runtime inventory is `244` files. Runtime RID is `win-x64`,
entry point is `UnityResDB.Sidecar.exe`, and the Runtime manifest SHA-256 is
`5e5f97ce302cff6b15966f2e0ff90e038f091c45f217b3ca121b9c6fc6770f74`, matching
the release binding. The previous thirteen workspace `dist` release
directories were retained.

The packaged installer was invoked exactly once against that same release:

```text
pwsh -NoLogo -NoProfile -NonInteractive -File
  dist/0.3.0-preview.1-task096-zt-20261014a/package/com.rice.unity-resdb/
  Tools~/RuntimeInstall/Install-ClientRuntime.ps1
  -ReleaseRoot dist/0.3.0-preview.1-task096-zt-20261014a
  -ProjectRoot F:/work/ZT/Client -Activate
```

Installer exit was `0`; it selected
`Library/ResDB/runtime/releases/task096-zt-20261014a/win-x64` and preserved the
old `task090-attempt5-20261014` release plus the other old releases and sidecar
directories. The installed Runtime manifest hash equals the release hash and
the entry point exists. The existing launcher was then run in validation-only
mode (exit `0`) and returned the exact installed Sidecar path; it did not start
the Service or an index.

Because the packaged Runtime installer intentionally does not rewrite Unity UPM
files, the separately authorized package-reference switch changed only the
`com.rice.unity-resdb` value in `F:\work\ZT\Client\Packages\manifest.json`
and the matching `version` value in `packages-lock.json` to the same immutable
release path. Post-switch SHA-256 values are respectively
`b6d0ed53412100f98fb855a2fd9f39616781275083adfe53e460c806fcc7c5eb` and
`679b3b92313958606d735cfc2f63f760930c165b155e2cba26db6e2ec33a07e3`;
unrelated dependency values were left untouched.

Bounded post-install readiness capture (read-only) recorded the exact active
release/runtime identity, Package reference/lock agreement, project id
`6663851e-c6e9-434c-9e01-c28391c7d981`, instance id
`da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`, config
hash `8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`, and
settings hash
`11573438c1407a8404fab348971f50ac0fee7c26d89ac49730fa52b9c33de1cc`.
No target Unity/Sidecar process, pending claim or command, or staging entry was
present. Historical worker control records, queue lock, index lock, project
identity/settings, index/generation data and evidence were preserved. Service
status remained `idle` with terminal historical command data; owner JSON still
reported `active` but its PID was absent, so this is a filesystem readiness
capture rather than live Service-ready evidence.

No Unity, MCP, BatchMode, process kill/restart, environment/Git mutation,
profile activation, control click, Full Rebuild, Worker, or index was run. No
cleanup was performed beyond the publisher's owned temporary staging cleanup;
the completed release and owned build outputs remain available. No source or
consumer settings/identity/index/queue/evidence outside the two package
reference fields and the installer-owned Runtime pointer were changed.

`next_handoff`: `ready_for_user_reopen=true`. Parent Planner -> User: open
`F:\work\ZT\Client`, wait for Unity compilation to complete, confirm there are
no Console errors and that Project Control is visibly ready/connected, then
report that state. Do **not** click First Full Index/Full Rebuild; the parent
will issue the next bounded-run instruction after readiness.

Completed: one matching immutable Package/Runtime release published and
installed, package references switched, and bounded filesystem readiness
captured; writer released.
Next actor: Parent Planner -> User.
Next action: reopen ZT, confirm compile/no Console errors and visible Project
Control readiness; do not start indexing.

## Result — Coder Attempt 2026-10-14 (post-reopen readiness capture)

The User reopened `F:\work\ZT\Client` and supplied a Project Control Setup
screenshot showing Package `0.3.0-preview.1`, the expected project path/ID, and
`development_validation/v2` at activation epoch `1` (`Activated`). The screenshot
does not show the Console, and the User did not explicitly report a clean
Console, so `human_compile_clean` remains **UNCONFIRMED**; no compile verdict is
inferred.

One bounded read-only capture was taken after reopen. Unity process identity is
PID `48868`, executable
`F:\unity\unity-2022.3.47f1\Editor\Unity.exe`, with process start Unix ms
`1791986322966`, exactly matching `editor-session.json`; the session state is
`open` and bound to project
`6663851e-c6e9-434c-9e01-c28391c7d981`, instance
`da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`, package
`0.3.0-preview.1`, and config hash
`8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`.
`project.json` settings hash remains
`11573438c1407a8404fab348971f50ac0fee7c26d89ac49730fa52b9c33de1cc`.

The active Runtime pointer SHA-256 is
`b0e91ca91bf4483440d2f65bb7deedb11fb910ead1da6f7ae8e702303b850d09` and
selects `releases/task096-zt-20261014a/win-x64`. Its Runtime manifest is
`0.3.0-preview.1`, RID `win-x64`, inventory `244`, and SHA-256
`5e5f97ce302cff6b15966f2e0ff90e038f091c45f217b3ca121b9c6fc6770f74`, matching
the active binding and the immutable release. Both ZT Package references still
select that same release; manifest and lock SHA-256 remain respectively
`b6d0ed53412100f98fb855a2fd9f39616781275083adfe53e460c806fcc7c5eb` and
`679b3b92313958606d735cfc2f63f760930c165b155e2cba26db6e2ec33a07e3`.

No Service process or Worker process is currently bound. The retained Service
owner record still names PID `60684`, `leaseState=active`, launch ID
`6f2289ef-ae16-4b32-8ca2-40e3a39c36bf`, and heartbeat
`2026-10-14T08:57:13.4941623Z`, but PID `60684` is absent; this is stale owner
metadata, not live Service readiness. The Project Service status remains the
historical terminal record (`service_state=idle`, `command_completion=completed`,
`command_publication=not_published`, `worker_phase=failed`, empty active
generation, `first_full_complete=false`) and matches the reopened project and
instance. The active profile file is present with
`profile_id=development_validation`, `profile_version=2`, configuration hash
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`, and
`activation_epoch=1`, matching the human screenshot.

The external command directory is absent and claims count is `0`; Service
staging is absent. No target Sidecar process was observed. Historical Worker
control records remain retained, but no current Worker, command, claim, or
staging entry was present. No button, Retry, Initialize, Unity/MCP/BatchMode,
Worker, index, process mutation, repair, or rerun was performed.

`next_handoff`: `ready_for_user_start=false` until the User explicitly confirms
compilation completed without Console errors and Project Control is visibly
ready/connected. Parent Planner should keep the First Full Index/Full Rebuild
button untouched and decide any separate Service-readiness handoff; this Coder
does not start or repair it.

Completed: one post-reopen read-only identity/readiness capture with the human
activation evidence bound; writer released.
Next actor: Parent Planner -> User.
Next action: obtain explicit human compile-clean plus visible Project Control
ready/connected confirmation; do not click or start indexing.

## Result — Coder Attempt 2026-10-14 (post-Retry Service readiness capture)

The User performed the single human `Retry Service` action and supplied a Setup
screenshot. This Coder performed one bounded read-only capture afterward. No
second Retry, Initialize, Index, Full Rebuild, Unity/MCP launch, repair or rerun
was performed.

Identity binding is exact. Unity remains PID `48868`, and the open editor
session's process-start Unix ms still matches `1791986322966`. The live Service
is `UnityResDB.Sidecar.exe` PID `45364` at the installed path
`F:\work\ZT\Client\Library\ResDB\runtime\releases\task096-zt-20261014a\win-x64\UnityResDB.Sidecar.exe`
with command line `service --project-root F:\work\ZT\Client`. Its process start
UTC ticks `639275860608502810` exactly match `service-owner.json`, which binds
project `6663851e-c6e9-434c-9e01-c28391c7d981`, instance
`da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`, launch ID
`b64f14f2-2074-42ef-901a-7116271473d1`, heartbeat
`2026-10-14T14:49:44.1267634Z`, sequence `114`, and `leaseState=active`.

Package/runtime binding remains unchanged: Package `0.3.0-preview.1` in both
manifest and lock selects `task096-zt-20261014a`; the active Runtime pointer
selects the same `win-x64` distribution and its manifest SHA-256 remains
`5e5f97ce302cff6b15966f2e0ff90e038f091c45f217b3ca121b9c6fc6770f74`. The
project config hash is
`8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`, settings
hash is `11573438c1407a8404fab348971f50ac0fee7c26d89ac49730fa52b9c33de1cc`,
and active profile is `development_validation/v2`, configuration hash
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`, epoch
`1`.

The capture found no active Worker process, no command directory, zero claims,
and no Service staging directory. Historical Worker control records remain
retained. The current Project Service status has no command or generation,
`worker_phase=none`, `dirty=false`, empty active generation, and
`first_full_complete=false`; however its persisted `service_state` is
**`stopped`**, not the requested `idle`, despite the live owner/Service process.
The status record was updated at `2026-10-14T14:49:44Z` and therefore this is a
real binding/status inconsistency rather than an absent-file condition. It is
preserved as observed; the Coder does not repair or restart the Service.

Readiness verdict for the next user action is
`ready_for_user_start=false` because the status/owner boundary is inconsistent.
The human screenshot's activation epoch remains retained, and previous human
compile evidence remains unchanged: the screenshot did not show Console and no
explicit compile-clean statement was supplied, so `human_compile_clean` is
still **UNCONFIRMED**. Do not set the 750-second budget or click First Full
Index/Full Rebuild until Parent/User resolves the visible Service status and
explicitly confirms compile-clean plus Project Control ready/connected.

Completed: one post-Retry read-only Service/process/identity capture; no user
control was clicked by Coder and no operational run started; writer released.
Next actor: Parent Planner -> User.
Next action: preserve this status/owner inconsistency and obtain explicit
ready/connected plus compile-clean confirmation before any one-run handoff.

## Human compilation confirmation — 2026-10-14

User explicitly confirmed: "编译完成 没有报错". Human compilation/no-error
confirmation is now received; the earlier UNCONFIRMED observation remains
historical. This does not establish a live Service, whose last capture had no
matching process. The existing grant covers one normal visible Setup > Retry
Service action, followed by bounded read-only Service/profile/release readiness.
No Initialize, profile reactivation or First Full Index is needed at this step.

Next actor: User.
Next action: click Retry Service once and report completion; parent then resumes
the declared Coder for read-only readiness before the single diagnostic Start.
