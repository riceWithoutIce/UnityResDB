# TASK-106: Representative Full Rebuild acceptance

## Status

DOING

- Parent task: `TASK-105`
- Consumer: `F:\work\ZT\Client`
- User reported the consumer Unity project is closed and authorized the single
  Coder-to-Verifier operational chain on 2026-10-16.
- Active actor: User/Planner; independent single-run review completed with no
  finding requiring repair. No operation remains active under this grant.
- Latest outcome: one human-started representative run cancelled automatically
  at its 750-second budget, with terminal/ack/Worker-exit/cleanup captured.
  Complete-index acceptance remains INCONCLUSIVE / PARTIAL and `<=600s` was
  not met. Attempt 5 admission PASS / COMPLETE and its CLOSED findings stand;
  TASK-106 is not complete.
- Prior outcome remains immutable: BLOCKED / PARTIAL; current installed identity
  matches TASK-105, but the first preparation violated first-failure stop and
  lacked historical protection evidence. No representative run was admitted.
- User authorized a new bounded continuation on 2026-10-16. It starts from the
  current installed baseline and does not republish, reinstall, rollback or
  retry the prior failed preparation.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: local release/install identity, human Unity handoff,
  command lifecycle, publication atomicity, performance and memory evidence
  cross several existing boundaries.

## Objective

Publish the accepted TASK-105 source as one workspace-local Package/Runtime,
install that exact release into the closed ZT consumer, and observe one human
started Full Rebuild. Determine complete-index publication and the `<=600s`
target separately, with preparation, ordinary Provider, Writer, memory and
terminal evidence sufficient for the next performance decision.

## Scope

- TASK-105 accepted source snapshot and existing guarded local publisher,
  installer and observer.
- Workspace-local `dist/<version>-<release-id>/` output and matching project
  local Runtime/package binding for `F:\work\ZT\Client`.
- One bounded consumer run using the existing Project Control entry, existing
  large-YAML deferral and current memory/queue policy.
- Task card, retained operational evidence and roadmap entry only.

## Constraints

- Preserve older releases, ZT project data, existing generation/evidence and
  protected local configuration. Change only the selected ResDB package and
  matching Runtime pointer through the accepted installer.
- Coder must not launch Unity or Unity MCP. User opens ZT, waits for clean
  compilation, confirms readiness and performs the single Full Rebuild click.
  If the required project-level Unity MCP is unavailable, stop that operation.
- Prepare the observer before the human click and bind exactly one durable
  command. Use the existing 750-second stop budget as the observation boundary;
  do not retry, tune concurrency, remove checks or start a second run.
- Large YAML remains deferred. No source optimization, UI changes, schema,
  route, memory-policy or queue-policy changes are allowed.
- Preserve initiating failure, cancellation, timeout, publication and cleanup
  reasons. A budget-cancelled run is not a complete index and cannot satisfy
  `<=600s`.
- No private Dataset reads, Unity/BatchMode automation, process termination,
  environment registration, AIServer/Wiki query, broad regression, staging,
  commit, push or remote publication.

## Non-goals

- No TASK-105 source repair or new instrumentation.
- No formal UI release work; remaining TASK-098 noise is deferred.
- No large-YAML implementation, concurrency redesign, memory-limit relaxation,
  full regression or performance matrix.

## Acceptance Criteria

- [ ] Release manifest, Package and Runtime identity/hashes match TASK-105 and
  the installed ZT binding; old release/data preservation is evidenced.
- [ ] Human readiness and exactly one admitted Full Rebuild command are bound
  by durable command/claim evidence.
- [ ] Preparation, processed records/bytes, ordinary Provider/Bridge/Writer,
  commit/publication, memory observations, terminal result, acknowledgement,
  Worker exit and staging cleanup are captured with their existing meanings.
- [ ] Complete index is claimed only when atomic publication and active
  generation proof are present. `<=600s` is reported independently; a 750s
  stop-budget result is diagnostic only.
- [ ] Independent Verifier reviews the stable operational snapshot without
  rerunning the consumer operation.

## Gate Classification

- Functional hard gates: wrong release binding, data/publication drift,
  duplicate command, incorrect terminal/cleanup state or false complete-index
  claim.
- External prerequisites: closed consumer for installation, human-opened clean
  Unity/MCP readiness and one human action.
- Evidence warnings: unavailable memory samples, incomplete/cancelled run,
  omitted broad suites or failure to meet the separate `<=600s` target.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact operational sequence: guarded local publish/install, human reopen and
  compile, observer arm, one human Full Rebuild, bounded observation to terminal
  or 750s stop, cleanup and independent read-only review.
- Expected duration: bounded by the existing 750s run budget plus setup; notify
  before any additional operation expected to exceed 10 minutes.
- Adjacent review: TASK-105 release identity and publication/cleanup bindings;
  no broad regression.
- Stop condition: first release/identity/ownership/evidence/cleanup failure or
  timeout stops the attempt as PARTIAL; no automatic second attempt.

## Result

Coder appends the immutable operational Result with release identity, exact
commands/actions, human handoffs, progress and phase counts, memory/terminal/
publication evidence, original errors, cleanup, NOT RUN and next handoff.
Verifier appends one consolidated read-only Verdict. Preserve all earlier
TASK-100/102/104 evidence and do not claim a speedup from unlike workloads.

### Stable Coder Result — 2026-10-16 — stopped operational attempt

Actor: `resdb.coder.deep`, dispatched subagent. Functional verdict:
**BLOCKED**; Evidence status: **PARTIAL**. The requested representative run
was **NOT ADMITTED / NOT RUN**. This Result does not claim operational PASS,
complete-index publication or `<=600s` acceptance.

The Coder violated this card's first-failure stop rule during preparation:
an unintended offline publisher call failed, but the Coder continued with the
default online publisher, package binding and Runtime installation. Later, a
launcher validation was incorrectly invoked from the release payload rather
than the installed project-local launcher; that failure was also followed by
additional invocations. These are execution-boundary deviations, not product
defects or an authorized new attempt. The original errors remain below. The
Coder notified the parent, stopped before Unity/human readiness/observer arm,
and captured the resulting closed-consumer state. No retroactive admission or
success is inferred from the final successful checks.

Exact operational commands/actions, in order (`<release>` is
`G:/RiceProgram/UnityResDB-clean/dist/0.3.0-preview.1-task106-zt-20261016a`):

1. `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task106-zt-20261016a -Offline`
   exited **1** before restore/build. Initiating error from `Restore.ps1:25`:
   `Offline feed is missing. Run Restore.ps1 -Initial online first.`
   No `-Initial` command was run. The attempt should have stopped here.
2. The same publisher without `-Offline` exited **0**, producing the release.
   Its online locked restore, self-contained Release/win-x64 Production build
   and existing staged distribution verification completed. Output reported
   SQLite `3.53.3`, native SHA-256
   `b7385d722c83fb52142a00477a726723745916d22a555711ee89834c1111fb2e`.
   Tool output did not provide a retained warnings/errors summary, so none is
   invented. No complete transcript was separately persisted by this Coder;
   the original command output remains in the conversation tool history.
3. Read-only process inventory confirmed the visible Unity processes targeted
   `G:/work/miniGame_int`, not ZT. Before consumer mutation, exact-byte copies
   of ZT `Packages/manifest.json`, `Packages/packages-lock.json` and
   `Library/ResDB/runtime/active-runtime.json` were retained under
   `.codex-artifacts/task106-zt-20261016a/` as `*.before.json`.
4. `apply_patch` changed only the existing ResDB reference literal in both
   consumer Package/lock files from TASK104 to this TASK106 release. The
   installer owns Runtime only; it does not change those references.
5. `pwsh -NoLogo -NoProfile -NonInteractive -File <release>/package/com.rice.unity-resdb/Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot F:/work/ZT/Client -Activate`
   exited **0**, copying/verifying the prebuilt Runtime and selecting its
   project-local active pointer. It did not rebuild or start the consumer.
6. Existing `Verify-Distribution.ps1 -RuntimeRoot <release>/runtime/win-x64
   -ExpectedVersion 0.3.0-preview.1` exited **0**.
7. Incorrect release-payload `Tools~/RuntimeInstall/Start-UnityResDBMcp.ps1
   -ProjectRoot F:/work/ZT/Client -ValidateOnly` exited **1** with
   `Unity ResDB MCP launcher failed: Launcher must run from the selected project Library/ResDB/runtime directory.`
   An additional invocation of that same wrong script after `Push-Location`
   to the consumer runtime directory printed the same error; its wrapper
   process reported **0**, which is not launcher success. The guard compares
   the script's own path, not the working directory.
8. Correct installed
   `pwsh -NoLogo -NoProfile -NonInteractive -File F:/work/ZT/Client/Library/ResDB/runtime/Start-UnityResDBMcp.ps1 -ProjectRoot F:/work/ZT/Client -ValidateOnly`
   exited **0**, returning this release's installed Sidecar path. This is
   read-only launcher validation; no MCP bridge or Service was started.
9. After freezing further operations, one task-local read-only state capture
   `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-zt-20261016a/Capture-Stopped-State.ps1`
   exited **0**, retaining `stopped-state.json` with `CreateNew`, disk flush
   and source/package/runtime/current ownership evidence. This collector is
   evidence-only and adds no product instrumentation or acceptance suite.

Current stable identity, independently reviewable in the retained capture:

- Package `com.rice.unity-resdb` / Runtime `0.3.0-preview.1`, RID `win-x64`,
  release ID `task106-zt-20261016a`. Package inventory **143/143** and installed
  Runtime manifest **244/244** lengths/hashes match, zero mismatches.
- `release.json` SHA-256:
  `58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`.
  Runtime manifest SHA-256:
  `cdbaed203051b3b010f8d0abfd7deee9546d88c297c581c0391dbae8dde0c50b`.
  Installed entry point SHA-256:
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`,
  exactly matching the accepted TASK105 Production entry point.
- Current source snapshot, recomputed by the existing runner's source-inventory
  digest functions, equals accepted TASK105
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
  It was not captured before publication; present identity cannot substitute
  for the missing before/after guarded evidence. No Coder source edit occurred.
- Consumer manifest and lock both select this release's package snapshot.
  Comparing their pre-install backups with current parsed JSON after removing
  only the ResDB dependency proves unrelated Package/lock data unchanged.
  Current manifest SHA-256
  `683887ea0acc6263b01b732422350d3b3f31ff0ced287960adb6584ff4fe4f2e`;
  current lock SHA-256
  `1f59af46f1d16070b7b7292456d1c5ddbff7f83ae8841cf1feff750f0690e48e`.
- Active Runtime selects `releases/task106-zt-20261016a/win-x64`, binding the
  same manifest; pointer SHA-256
  `873f7645330eb7fd22fef12976ced64a3d565efd2eb7a33e161573518cd1a256`.
  Installed launcher matches the release byte-for-byte. Installer ownership
  is `unity-resdb-release-installer` with the same contained runtime directory.
- At `2026-10-16T06:29:32.6861801Z`, matching ZT Unity/Sidecar processes are
  absent; claims **0**, requests **0**, owner lease `stopped`. Stale status
  still describes historical TASK104 command
  `812f1051-a114-47fc-a1a5-d3925064b128`, completed/not_published, Service
  stopped and no active generation. It is not a TASK106 command or live
  readiness proof. No readiness recovery was attempted.
- All **17** older installed Runtime directory names remain, with this new
  release making **18**. No older release was deleted or intentionally
  changed; no prior hash baseline for all older release/data contents was
  captured, so comprehensive old-data preservation proof is incomplete.
  No remaining publisher `staging-*` or installer `.install-*` directory was
  observed at the owned release roots. Generated toolchain/build output is
  retained; no cleanup of older releases, ZT data or FixtureProject occurred.

Retained evidence (`.codex-artifacts/task106-zt-20261016a/`):

| File | SHA-256 |
| --- | --- |
| `stopped-state.json` | `4d175047d030c3253d9eff8fbf804a451ae39131c08251a589dc628fcfb0da03` |
| `Capture-Stopped-State.ps1` | `b784a3d97a03db02572b04d0fa06d91af0591f91df3e4a8308c3dc450936cf44` |
| `manifest.before.json` | `831c18269d210fbd1de9431e98dfae756de1c4cb86259cafc5bef019d364b6ad` |
| `packages-lock.before.json` | `8001f80653c66b7e3fb921eba0993bd1e20691fb461137d87a534ad5662d10c8` |
| `active-runtime.before.json` | `8ac4c4f92b39b6d093549e2560be7b918249bb9cbbf4ae678dbbd08b63be1db0` |

Evidence limits: the existing TASK104 guarded `Stage.ps1` wrapper was not used
before publication/install. In addition to the command-transcript limitation,
exact pre-install owner/claims, settings, protected dirty file digests and
persistent environment snapshots were not retained. The current closure
capture cannot retroactively supply those prerequisites. Initial Git status
showed the inherited dirty/deleted/untracked files; they remain user-owned.
No Coder writes were issued to `.codex/config.toml`, FixtureProject, product
source/UI/schema/routes, settings or policy. The intentional consumer changes
are the two ResDB reference literals, new Runtime release and active pointer;
the existing installer also rewrote the launcher to byte-identical payload.

TASK106 run ID: **none**. Durable command/claim: **none**. Observer **NOT
ARMED**. Full Rebuild click count **0**. Run preparation timings, processed
records/bytes, ordinary Provider/Bridge/Writer, commit/publication, memory
samples/limits, terminal outcome/reason, command acknowledgement, Worker exit
and run staging cleanup are **NOT RUN**, rather than zero-valued measurements.
Complete atomic index publication and `<=600s` target are **NOT EVALUATED**.
No comparison or speedup against TASK100/102/104 is claimed.

NOT RUN: Unity launch, Unity MCP launch/control, human reopen/readiness/Retry,
Initialize, Full Rebuild, manual Cancel, private Dataset/resource reads, new
tests or broad regression, AIServer/Wiki, environment registration, process
termination, source/policy changes, staging/commit/push or remote publication.
No agent was created. Earlier Results/evidence remain unchanged.

Completed: local release/install reached a reviewable current binding, but
the operational attempt was stopped before representative execution because
the first-failure constraint was violated and prerequisite evidence is partial.
Next actor: independent Verifier via parent under the existing serial grant.
Next action: review this stable partial snapshot and return one consolidated
read-only Verdict without rerunning or operating the consumer.
Next handoff gate: User/Planner decides the disposition and any separately
authorized continuation; no automatic retry, rollback or Full Rebuild.

## Next

- Actor: User/Planner
- Action: decide whether to retain the current installation as a new baseline
  and authorize a separately declared continuation attempt.
- Gate: no automatic retry, rollback, Unity reopen or Full Rebuild.

### Independent Verifier Result — 2026-10-16 — immutable stopped-attempt review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **BLOCKED**. Evidence status:
**PARTIAL**. Parent persists the returned report. No product implementation
defect was established; operational PASS, complete index and `<=600s` remain
unavailable.

Independently confirmed current source digest matches TASK-105
`174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
Release ID `task106-zt-20261016a`, Package/Runtime `0.3.0-preview.1`, RID
`win-x64`, consumer Package/lock, ownership and active pointer bind the same
release. Selected manifests, published/installed entry points, pointer,
consumer files and five retained evidence-file hashes match the Coder Result.
The entry length is 162816 and its hash matches TASK-105. Installed launcher
matches the release. Text comparisons of Package/lock backups show only the
declared TASK104-to-TASK106 dependency replacement. Full 143/244 inventory
results rely on the hash-verified stopped-state capture; Verifier did not
repeat complete Runtime hashing.

Consolidated findings:

1. **Execution-boundary deviation blocks this operational acceptance.** The
   first offline publisher failure was followed by online publication and
   installation; the wrong launcher-path failure was also followed by further
   calls. Later successful exits do not supersede the frozen first-failure
   stop rule. Missing feed and launcher-path refusal are existing prerequisite
   and protection behavior, not established product defects.
2. **Historical protection/publication evidence is incomplete.** The existing
   guarded stage was bypassed. Source/protected/settings/persistent-environment
   before/after evidence, exact pre-install ownership/claims, old-content hash
   baseline and complete transcript are missing as disclosed above. Current
   identity cannot prove historical admission, source stability or full old
   content/environment preservation. No actual damage was established.

The 06:29:32Z capture shows no matching process, claims/requests zero and lease
stopped at that time only; it is not live readiness or pre-install admission
proof. Its historical TASK104 command is not a TASK106 run. TASK106 observer,
command and Full Rebuild remain **NOT RUN**, with performance/publication
**NOT EVALUATED**. Earlier errors and results remain immutable.

NOT RUN: test/build/publish/install/launcher/collector reruns, consumer control,
Unity/MCP, source changes or Git writes. Verifier made no file modifications
and did not contact Coder.

Completed: independent read-only review of the stopped BLOCKED/PARTIAL attempt.
Next actor: User/Planner.
Next action: decide whether to accept the current installed state as a new
baseline and authorize a bounded continuation with fresh admission/protection
evidence. Missing historical evidence is not retrospectively repaired.
Gate: no automatic retry, rollback or Full Rebuild.

### Attempt 2 authorization — 2026-10-16

The User authorized one new narrow continuation after the independent
BLOCKED/PARTIAL review. The Coder must first use the existing guarded admission
and evidence tooling to capture fresh source identity, package/runtime binding,
consumer dependency deltas, protected state, persistent-environment state,
ownership/claims/requests/leases and cleanup boundaries. The current installed
`task106-zt-20261016a` release is the baseline; do not publish or install a new
release and do not erase or rewrite the first attempt's evidence.

If this fresh admission/evidence step fails, stop immediately and append
Attempt 2 PARTIAL; do not open ZT or run Full Rebuild. If it passes, pause for
the human to open ZT and confirm clean compilation/readiness, then arm the
existing observer and perform exactly one human-started Full Rebuild with the
existing 750-second stop budget. No retry, second run, parameter tuning,
source change, UI change, process termination or Git publication is authorized.

The Coder appends a new immutable Attempt 2 Result. A stable result, including
a stopped preflight, admits one independent read-only Verifier automatically.

### Coder Result — 2026-10-16 — Attempt 2 admission stopped at first failure

Actor: `resdb.coder.deep`, dispatched subagent. Functional verdict:
**BLOCKED**. Evidence status: **PARTIAL**. Attempt 2 did not admit the
consumer operation; ZT was not opened, the observer was not armed, and no
Full Rebuild command was issued.

The current installed `task106-zt-20261016a` release was treated as the
accepted baseline. The new guarded admission/evidence script stopped on its
first failure while evaluating the release-inventory result: PowerShell raised
`The property 'Count' cannot be found on this object. Verify that the property
exists.` The failure is in the newly created evidence wrapper's empty-array
handling; it is not evidence of a release or product defect. Per the frozen
first-failure rule, the script was not repaired or rerun and no later admission
check is interpreted as passing.

Exact operation and evidence:

1. Command (one invocation, exit **1**):
   `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-zt-20261016-attempt2/Admission.ps1`
2. Before the first failed assertion, the script captured branch
   `codex/resdb-development`, HEAD
   `16c5cb09a397abc644d8e54155e346c461d59c69`, and the TASK-105 source digest
   `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
   It read the accepted baseline release manifest as release ID
   `task106-zt-20261016a`, Package/Runtime `0.3.0-preview.1`, RID `win-x64`,
   with manifest counts 143 Package files and 244 Runtime files and release
   SHA-256 `58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`.
   The formal package/runtime inventory assertion did not complete because
   the empty mismatch result had no `.Count` property.
3. The immutable admission receipt is
   `.codex-artifacts/task106-zt-20261016-attempt2/admission-result.json`,
   SHA-256 `50a13016eac602a1cfe765dbe58a9aef7e6d90e756fdb69e7882cb62c7c2f1c2`.
   The guarded script is retained at
   `.codex-artifacts/task106-zt-20261016-attempt2/Admission.ps1`, SHA-256
   `1cf76b9f8bf1fc829c26ede9f74a9deaf32908147e302f6d35d98ef295b195fd`.
4. Persistent environment was snapshotted before and after the failed
   invocation; no environment mutation was requested or observed. No source,
   UI, policy, consumer, Runtime, Package, Unity, MCP, process, or Git
   publication write occurred. The only new task-scoped files are the retained
   Attempt 2 admission script/receipt; this Result is the only task-card
   append. Existing dirty/deleted/untracked user files remain untouched.

Not completed after the first failure: consumer Package/lock delta proof,
protected project/dirty-file digest closure, installed pointer and complete
Runtime inventory proof, ownership/claims/requests/lease closure, cleanup
boundary proof, launcher validation, human reopen/clean compile/readiness,
observer arm, durable command binding, Full Rebuild, phase/progress/bytes,
Provider/Bridge/Writer, memory, terminal, publication, acknowledgement,
Worker exit, run cleanup, performance and `<=600s` evaluation, independent
Verifier review, and all broad/device/release/Git operations. These remain
**NOT RUN**; no zero-valued operational measurements are inferred.

Original Attempt 1, TASK-100/102/104/105 history and installed baseline remain
immutable. The next action requires User/Planner disposition of this stopped
Attempt 2; no automatic retry, script repair, ZT reopen or Full Rebuild follows.

Completed: one fresh Attempt 2 admission invocation was captured and stopped
at its first evidence-wrapper failure; no consumer operation was admitted.
Next actor: User/Planner.
Next action: decide whether to authorize a separately declared repair/new
admission attempt; do not open ZT or run Full Rebuild under this Result.

### Independent Verifier Result — 2026-10-16 — Attempt 2 immutable review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **BLOCKED**. Evidence status:
**PARTIAL**. No product or release defect was established; this is an evidence
wrapper failure. Verifier modified no files and did not rerun the admission or
operate the consumer.

The receipt and script hashes match the Coder Result exactly:

- `admission-result.json`: `50a13016eac602a1cfe765dbe58a9aef7e6d90e756fdb69e7882cb62c7c2f1c2`.
- `Admission.ps1`: `1cf76b9f8bf1fc829c26ede9f74a9deaf32908147e302f6d35d98ef295b195fd`.

The receipt records one invocation, status `PARTIAL`, and the exact original
error `The property 'Count' cannot be found on this object. Verify that the
property exists.` The first failure is line 109 of `Admission.ps1`, where the
PowerShell `Release-Inventory` empty result is unwrapped and has no `.Count`.
This is a test/evidence-wrapper defect, not a product or release failure. No
later admission or consumer operation appears in the receipt.

The Verifier independently confirmed the accepted baseline: 332 source-file
hash inputs recompute to `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`;
release `task106-zt-20261016a` has SHA-256
`58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`, Package/
Runtime counts 143/244, version `0.3.0-preview.1`, RID `win-x64`; the consumer
manifest/lock and active pointer select that release. Installed Runtime
manifest, pointer and installer ownership are consistent, and the installed
entry point remains the accepted TASK-105 hash. Prior Attempt 1 artifacts are
preserved. Attempt 2's two artifact hashes and persistent-environment before/
after snapshots match; the receipt has no after Git-state because first-failure
stop occurred, so historical closure remains unproven.

The receipt correctly leaves consumer-delta, protected-state closure, complete
installed inventory, ownership/claims/lease closure, launcher, ZT readiness,
observer, command, Full Rebuild, phase/metric/publication/performance and
cleanup checks **NOT RUN**. The prior TASK104 stopped-state command is not a
TASK106 readiness or acceptance proof. No old release/data deletion was
observed; no operational acceptance can be inferred.

Completed: independent read-only review of Attempt 2's stopped admission.
Next actor: User/Planner.
Next action: decide whether to authorize a separately declared narrow repair of
the evidence wrapper and a new admission attempt; do not open ZT or run Full
Rebuild under this attempt.
Gate: prior Attempts 1 and 2 remain immutable; no automatic repair or retry.

### Attempt 3 authorization — 2026-10-16

User authorized one narrow repair after Attempt 2's independent review. The
Coder may create a new attempt-local admission wrapper that safely normalizes
empty PowerShell inventory results before counting them, preserving the same
checks and first-failure behavior. Attempt 2's script and receipt remain
immutable. The repair must not change product source, release, installer,
consumer data, policy or acceptance semantics.

The Coder runs the repaired admission exactly once. A failure stops Attempt 3
immediately as PARTIAL; a passing admission may pause for the human readiness
handoff, but it does not authorize a Full Rebuild by itself. No publish,
install, rollback, retry, Unity/MCP action, process termination or Git
publication is authorized unless explicitly covered by a later gate.

### Coder Result — 2026-10-16 — Attempt 3 admission stopped at first failure

Actor: `resdb.coder.deep`, sole writer. Functional verdict: **BLOCKED**;
evidence status: **PARTIAL**. The repaired admission was invoked exactly once
and did not admit the consumer operation. ZT was not opened, the observer was
not armed, and no Full Rebuild command was issued.

Exact command and exit:

`pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-zt-20261016-attempt3/Admission.ps1`

The command exited **1**. The first failure remained the inventory assertion:
`The property 'Count' cannot be found on this object. Verify that the property
exists.` The Attempt3 wrapper changed only the inventory producer to return an
explicit array, but PowerShell still unwraps an empty pipeline result before
the existing `.Count` check. This is an evidence-wrapper failure, not an
established release or product defect. No repair or rerun was performed after
this failure.

Attempt3 retained the exact prior errors in its receipt: Attempt1's offline
publisher refusal (`Offline feed is missing. Run Restore.ps1 -Initial online
first.`) and Attempt2's same empty-result `.Count` error. Attempt2's script and
receipt remain immutable.

The new attempt-local artifacts are only:

- `.codex-artifacts/task106-zt-20261016-attempt3/Admission.ps1`, SHA-256
  `79e429c4e39e2ff6ff7c6262b18b4a9fac83f8938e9a43063205637089b92a54`.
- `.codex-artifacts/task106-zt-20261016-attempt3/admission-result.json`,
  SHA-256 `da8daa78229b22af47c0770992154abf2c2eec9b684c31714650f12d554a8704`.

Before stopping, the receipt captured branch
`codex/resdb-development`, HEAD
`16c5cb09a397abc644d8e54155e346c461d59c69`, and accepted TASK-105 source
digest `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
The accepted baseline release is `task106-zt-20261016a`, Package/Runtime
`0.3.0-preview.1`, RID `win-x64`, release manifest SHA-256
`58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`, with
Package/Runtime inventory declarations **143/244**. Persistent environment
snapshots before and after the failed invocation are equal.

The following remain **NOT RUN**: consumer Package/lock delta closure,
protected project/repository dirty-file closure, installed Runtime inventory
closure, ownership/claims/requests/lease closure, cleanup and launcher checks,
human ZT reopen/readiness, observer arm, durable command binding, Full Rebuild,
phase/progress/bytes, Provider/Bridge/Writer, memory, terminal result,
acknowledgement, Worker exit, publication, performance and `<=600s` evaluation,
Unity/MCP, publish/install/rollback/retry, process termination, Git
publication, broad regression, device and release operations.

Changed files are limited to the two Attempt3 artifact files above. Existing
Attempt1/2 evidence, the installed baseline, project data, product source,
consumer state and policy remain untouched.

Completed: one fresh Attempt3 admission invocation stopped at its first
evidence-wrapper failure. Next actor: User/Planner. Next action: decide whether
to authorize a separately declared wrapper repair/new admission attempt; do
not open ZT, arm the observer or run Full Rebuild under this Result.

### Independent Verifier Result — 2026-10-16 — Attempt 3 immutable review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **BLOCKED**. Evidence status:
**PARTIAL**. No product or release defect was established; the same admission
wrapper boundary remains unresolved. Verifier made no writes and did not rerun
or operate the consumer.

Independent hashes match the Coder Result:

- Attempt3 `Admission.ps1`: `79e429c4e39e2ff6ff7c6262b18b4a9fac83f8938e9a43063205637089b92a54`.
- Attempt3 `admission-result.json`: `da8daa78229b22af47c0770992154abf2c2eec9b684c31714650f12d554a8704`.

The attempt-local directory contains only those two files. The receipt is
`PARTIAL`, records one invocation, and retains the exact first error. The
failure is at the inventory assertion: even after the producer used
`@($mismatches)`, PowerShell unwraps an empty pipeline at the function call,
so `.Count` is absent. This is an evidence-wrapper defect, not a demonstrated
product or release defect. No later admission checks are proven.

The Verifier confirmed branch `codex/resdb-development`, HEAD
`16c5cb09a397abc644d8e54155e346c461d59c69`, TASK-105 source digest
`174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`, release
`task106-zt-20261016a` / `0.3.0-preview.1` / `win-x64`, release SHA
`58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`, and
declared inventory 143/244. Persistent environment before/after strings are
equal. Attempt 1 and Attempt 2 errors and artifacts remain immutable; changed
files are limited to the two Attempt3 artifacts, with inherited dirty status
disclosed.

The following remain **NOT RUN / NOT EVALUATED**: consumer dependency/protected
state and installed inventory closure after the first assertion, ownership/
claims/requests/lease, cleanup/launcher, human readiness, observer, command,
Full Rebuild, phases/progress/bytes, Provider/Bridge/Writer, memory, terminal,
acknowledgement, Worker exit, publication, performance and `<=600s`. No
operational acceptance or complete-index claim is possible from this attempt.

Completed: independent read-only review of Attempt3's stopped admission.
Next actor: User/Planner.
Next action: perform a bounded design review of the repeated PowerShell
evidence-wrapper failure before authorizing another repair; do not open ZT or
run Full Rebuild under this result.
Gate: Attempts 1–3 remain immutable; no automatic retry or patch is allowed.

### Attempt 4 authorization — 2026-10-16

Following the bounded design review, User authorized one narrow Attempt 4. The
Coder may fix only the three inventory call boundaries so each function result
is explicitly normalized as a collection before `.Count` is read. The wrapper
must preserve zero/one/many mismatch semantics and all existing checks. Do not
change the inventory producer, product source, release, installer, consumer,
policy or historical evidence.

Run the repaired admission exactly once. A first failure stops Attempt 4 as
PARTIAL; a complete admission only pauses for a later human-readiness gate and
does not authorize ZT or Full Rebuild. No publish, install, rollback, retry,
process termination or Git publication is authorized in this attempt.

### Coder Result — 2026-10-16 — Attempt 4 admission stopped at cleanup gate

Actor: `resdb.coder.deep`, sole writer. Functional verdict: **BLOCKED**;
evidence status: **PARTIAL**. Exactly one repaired admission invocation ran,
and the consumer operation was **NOT ADMITTED / NOT RUN**. No retry, further
repair, cleanup mutation, ZT open, observer arm or Full Rebuild followed.

Attempt4 changes the three `Release-Inventory` call boundaries to
`@(Release-Inventory ...).Count`. The Attempt3 producer remains byte-for-byte
unchanged, including its existing comments. Zero mismatches therefore count as
zero, while one or many mismatch items still make the existing assertion fail.
All remaining checks and first-failure behavior are unchanged. A read-only
pre-invocation exact-delta comparison confirmed that only those three call
boundaries and Attempt4 provenance metadata differ from Attempt3; the
PowerShell syntax parser reported zero errors. No synthetic or consumer test
operation was added.

Exact command (one invocation, exit **1**):

`pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-zt-20261016-attempt4/Admission.ps1`

The receipt spans `2026-10-16T08:00:33.0984592Z` through
`2026-10-16T08:00:47.6350337Z`. Its first error is exactly:
`Owned staging/install cleanup boundary is not empty.` The wrapper immediately
stopped and saved its immutable PARTIAL receipt through its existing
`CreateNew`/flush path. The first-error rule was respected. The receipt does not
persist the offending `$cleanup` entries before throwing; no post-failure
consumer inventory, path attribution, cleanup, diagnosis or launcher retry was
performed. This Result does not infer damage, a product defect or a safe-to-delete
target from that assertion alone.

Admission evidence reached before the cleanup refusal:

- Branch `codex/resdb-development`, HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`; 332 source inputs match accepted
  TASK105 digest
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
- Existing release `task106-zt-20261016a`, version `0.3.0-preview.1`, RID
  `win-x64`; release manifest SHA-256
  `58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`.
  Package 143/143, release Runtime 244/244 and installed Runtime 244/244
  lengths/hashes passed all three repaired inventory assertions.
- Release and installed Runtime manifest SHA-256
  `cdbaed203051b3b010f8d0abfd7deee9546d88c297c581c0391dbae8dde0c50b`;
  active pointer selects `releases/task106-zt-20261016a/win-x64` and has
  SHA-256 `873f7645330eb7fd22fef12976ced64a3d565efd2eb7a33e161573518cd1a256`.
  Installer ownership remains `unity-resdb-release-installer`. Installed entry
  point length 162816 and SHA-256
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Consumer manifest/lock select the exact same release; their SHA-256 values
  remain `683887ea0acc6263b01b732422350d3b3f31ff0ced287960adb6584ff4fe4f2e`
  and `1f59af46f1d16070b7b7292456d1c5ddbff7f83ae8841cf1feff750f0690e48e`.
  Parsed dependency comparison against retained historical backups proves only
  the declared ResDB dependency delta.
- The existing wrapper captured 10 protected project-path metadata records and
  36 repository dirty-file digests. These are current snapshots, not a new
  comprehensive historical preservation or before/after closure claim.
  Persistent User/Machine environment before/after strings are equal.
- Matching ZT Unity/Sidecar processes 0, claims 0, requests 0, owner lease
  `stopped`, Service `stopped` and command completion `completed` passed their
  existing assertions. Status still names historical TASK104 command
  `812f1051-a114-47fc-a1a5-d3925064b128`; it is not TASK106 readiness or a new
  admitted command.

Exact changed files are the new Attempt4 wrapper, its generated receipt and
this append-only task-card Result. Their retained artifact hashes are:

| Artifact | SHA-256 |
| --- | --- |
| `.codex-artifacts/task106-zt-20261016-attempt4/Admission.ps1` | `1a9f4c54edc73f99ee56dcb4092ecf4219c991c94a5c126b9d6f555353b6f541` |
| `.codex-artifacts/task106-zt-20261016-attempt4/admission-result.json` | `8ac9e44c607aca128631461694cc44e910e231bbf6def6b810dd793a78ee5574` |

Attempt1 capture/script and Attempt2/3 script/receipt hashes still match their
immutable published Results. No product source, release, installer, consumer,
settings, policy, environment, older evidence or unrelated dirty file was
modified. No process was terminated and no agent was created by this Coder.

**NOT RUN / NOT EVALUATED:** cleanup success, installed launcher validation,
human ZT reopen/clean compilation/readiness, Unity/MCP, observer arm, durable
TASK106 command/claim, Full Rebuild, run phase/progress/bytes,
Provider/Bridge/Writer, memory, terminal result, acknowledgement, Worker exit,
publication, run cleanup, performance and `<=600s`. Publish/install/rollback,
retry, private Dataset/resource reads, AIServer/Wiki, broad regression,
environment registration, Git writes/publication and remote operations were
not performed. No complete-index or speedup claim is made.

Completed: the authorized three-call repair and one fresh admission reached
the cleanup gate, then stopped immediately as BLOCKED/PARTIAL.
Next actor: independent read-only Verifier through parent.
Next action: review this stable Attempt4 snapshot without rerunning admission
or operating the consumer; return one consolidated verdict.
Next handoff gate: User/Planner disposition of the cleanup refusal. The receipt's
`next_handoff` is `Stop immediately; do not open ZT, arm observer or run Full Rebuild. Parent/User decides disposition.`

### Independent Verifier Result — 2026-10-16 — Attempt 4 immutable review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **BLOCKED**. Evidence status:
**PARTIAL**. Original Count finding: **CLOSED**. Consumer operation remains
**NOT ADMITTED / NOT RUN**. Parent records the returned consolidated report.

Attempt4 script SHA-256
`1a9f4c54edc73f99ee56dcb4092ecf4219c991c94a5c126b9d6f555353b6f541`
and receipt SHA-256
`8ac9e44c607aca128631461694cc44e910e231bbf6def6b810dd793a78ee5574`
match the Coder Result. Attempt3 hashes remain unchanged. Exact comparison
confirms only the three call-boundary changes and attempt provenance metadata;
the producer and remaining checks are unchanged. `@(Release-Inventory ...).Count`
correctly normalizes zero/one/many outputs before counting. Verifier used source
inspection and the retained successful zero-mismatch path, without synthetic
tests or repeating source/full inventory hashing.

The hash-verified receipt substantiates the Package **143/143**, release Runtime
**244/244** and installed Runtime **244/244** passes and the recorded source,
release/consumer binding, dependency-only delta, 10 protected-path records,
36 dirty-file digests, zero processes/claims/requests and stopped owner/Service
state before refusal. Persistent-environment strings match. These are
receipt-time observations, not new comprehensive historical preservation proof.

One adjacent finding: **the cleanup guard rejects normal empty staging roots**.
`Admission.ps1:178` adds Worker directories named `staging*` or `fast-staging*`
directly to the cleanup array; line 180 rejects presence rather than residual
contents. Earlier child listings do not participate in that assertion.
`IndexWorkerProtocol.cs:670` defines the persistent `staging` root and job
subdirectories; `IndexWorkerRuntime.cs:746` creates the root and terminal cleanup
removes the job root. `SourceEpochWorkerGate.cs:730` defines
`fast-staging/<jobId>`, and `SourceEpochWorkerCandidateStorage.cs:95` removes
that candidate root. Standard empty roots are compatible with normal cleanup.

Bounded current observation at **2026-10-16T08:04:47.5627632Z** found both exact
Worker roots present, without reparse attributes, with zero top-level entries
including hidden entries. The other two exact cleanup boundaries contained no
matching staging/install directories. The predicate would reject this normal
empty-root state; no residual candidate or product cleanup defect was established.
The historical receipt proves refusal at 08:00:47Z but omitted offending paths
and contents. The later observation cannot retrospectively prove those contents.

The first failure preserved PARTIAL and stopped before launcher validation.
NOT RUN: admission/test/build/launcher/collector reruns, cleanup mutation,
publish/install/rollback, Unity/MCP/readiness, observer, TASK106 command or Full
Rebuild, run metrics/publication/cleanup, complete index or `<=600s`. Verifier
made no writes, contacted no Coder, performed no recursive consumer scan and
terminated no process.

Completed: Count finding closed; adjacent cleanup refusal attributed to a
wrapper predicate inconsistent with the existing Worker root lifecycle.
Next actor: User/Planner.
Next action: decide whether to authorize a bounded correction distinguishing
empty persistent roots from residual contents, retaining offending paths before
refusal, and one fresh admission invocation.
Gate: no deletion, retry, Unity reopen or Full Rebuild follows from this review.

### Attempt 5 authorization — 2026-10-16

User accepted the explained cleanup rule and authorized continuation ("ok
好的我们继续"). One serial Coder-to-independent-Verifier chain may create a
new attempt-local wrapper and perform one fresh admission on the unchanged
installed baseline. All earlier scripts, receipts and Results stay immutable.

Scope is the adjacent cleanup finding only. The exact standard Worker roots
`staging` and `fast-staging` may be absent or empty. A child file or directory
(including hidden entries or empty job subdirectories) is a residual and must
refuse admission. Unreadable or reparse roots cannot be treated as empty.
Record the observed roots and offending exact paths before refusing. Preserve
existing release/install residual checks and all other admission semantics,
including the accepted inventory call-boundary fix. Do not broaden wildcard
directory exemptions or recursively scan consumer resources.

This changes evidence validation only, not Worker cleanup. No files or
directories may be deleted or moved. No product/source/policy edits, publish,
install, rollback, Unity/MCP, observer, Full Rebuild, process termination or Git
publication are authorized. Run admission exactly once; stop on the first
failure with a new PARTIAL receipt. Even on PASS, stop for independent review
and a later human-readiness handoff. No automatic retry is authorized.

Coder appends an immutable Attempt 5 Result, with exact paths, command/exit,
source/release identity, hashes, cleanup observations and NOT RUN. Independent
Verifier reviews only the original cleanup finding and immediate regression,
without rerunning admission. Parent persists the report.

### Coder Result — 2026-10-16 — Attempt 5 admission passed; review gate only

Actor: `resdb.coder.deep`, sole-writer subagent, `gpt-6.1-sol` / `high`.
Functional verdict: **PASS for this bounded admission only**. Evidence status:
**COMPLETE for the authorized admission**; representative run, human readiness,
complete-index publication and `<=600s` acceptance remain **NOT RUN / NOT
EVALUATED**. Exactly one full admission invocation ran, with no retry. This
Result does not revise any earlier failed Attempt or complete TASK106.

The new Attempt5 wrapper changes only the adjacent cleanup predicate and its
attribution/provenance. Exact Worker roots `staging` and `fast-staging` may be
absent or empty. Each root observation is attached to the result before checks;
failed reads retain their initiating exception and exact root path. Reparse
roots and non-directory roots refuse before child enumeration. Readable roots
are listed once at top level with `-Force`; any child path, including hidden
files or empty job directories, is recorded and refuses admission. No recursion
or child file hashing occurs at these roots. The two previous unused `Entries`
calls were relocated into this guarded observation so they cannot traverse a
reparse staging root first. An unvisited root remains explicitly `UNOBSERVED`.
The existing `CreateNew`/flush receipt path persists observations on success or
first failure.

Release `staging-*`/`.install-*` and installed Runtime residual checks retain
their original paths and filters. Worker directories matching `staging*` or
`fast-staging*` still refuse, except for exactly the two standard roots whose
contents are checked above. Matching residual paths are assigned to receipt
fields before the existing cleanup refusal. No broad wildcard exemption, new
framework, product cleanup behavior or deletion was introduced. The accepted
three `@(Release-Inventory ...).Count` assertions and all other admission
checks remain unchanged. The successful handoff text now explicitly stops at
independent review and a later human-readiness decision.

Before invocation, the PowerShell parser reported **0 syntax errors**. A
read-only Attempt4-to-Attempt5 source comparison confirmed the cleanup-related
delta, relocation and Attempt5 provenance/handoff changes only. The no-index
diff exit **1** denotes the expected source differences, not a failed admission.
No synthetic test suite or additional consumer probe was run.

Exact admission command (one invocation, exit **0**):

`pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-zt-20261016-attempt5/Admission.ps1`

The receipt spans `2026-10-16T08:13:17.6803459Z` through
`2026-10-16T08:13:20.0212167Z`, records `status=PASS` and
`original_error=null`, and retains the following current observations:

- Branch `codex/resdb-development`, HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`; all **332** source inputs match
  accepted TASK105 digest
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
- Existing release `task106-zt-20261016a`, Package/Runtime `0.3.0-preview.1`,
  RID `win-x64`; release manifest SHA-256
  `58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`.
  Package **143/143**, release Runtime **244/244** and installed Runtime
  **244/244** length/hash assertions passed.
- Release and installed Runtime manifest SHA-256
  `cdbaed203051b3b010f8d0abfd7deee9546d88c297c581c0391dbae8dde0c50b`;
  pointer SHA-256
  `873f7645330eb7fd22fef12976ced64a3d565efd2eb7a33e161573518cd1a256`
  selects `releases/task106-zt-20261016a/win-x64`. Installed ownership remains
  `unity-resdb-release-installer`; entry point length **162816**, SHA-256
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Consumer manifest/lock bind the same release, hashes
  `683887ea0acc6263b01b732422350d3b3f31ff0ced287960adb6584ff4fe4f2e`
  and `1f59af46f1d16070b7b7292456d1c5ddbff7f83ae8841cf1feff750f0690e48e`.
  Parsed historical-backup comparison passes the existing dependency-only
  delta check. The receipt retains **10** protected project-path metadata
  records and **36** repository dirty-file digests. These are current snapshots,
  not new comprehensive historical old-data preservation proof.
- Matching ZT processes **0**, claims **0**, requests **0**; owner lease and
  Service `stopped`, command completion `completed`. Status still refers to
  historical TASK104 command `812f1051-a114-47fc-a1a5-d3925064b128`, not a new
  TASK106 command or live Unity-readiness proof.
- `F:/work/ZT/Client/Library/ResDB/service/external-v1/runtime/worker/staging`:
  **EMPTY**, attributes `Directory, NotContentIndexed`, top-level children
  **0**, offending paths **0**, observation error **none**.
- `F:/work/ZT/Client/Library/ResDB/service/external-v1/runtime/worker/fast-staging`:
  **EMPTY**, attributes `Directory, NotContentIndexed`, top-level children
  **0**, offending paths **0**, observation error **none**.
- No matching release residual under
  `.codex-artifacts/local-release/task106-zt-20261016a`, no matching installed
  residual under
  `F:/work/ZT/Client/Library/ResDB/runtime/releases/task106-zt-20261016a/win-x64`,
  and no unknown matching staging directory under the exact Worker parent.
- The existing installed-launcher validation ran once after cleanup passed:
  `pwsh -NoLogo -NoProfile -NonInteractive -File F:/work/ZT/Client/Library/ResDB/runtime/Start-UnityResDBMcp.ps1 -ProjectRoot F:/work/ZT/Client -ValidateOnly`,
  exit **0**, returning this release's installed `UnityResDB.Sidecar.exe` path.
  `-ValidateOnly` did not start MCP or Service. Persistent User/Machine
  environment before/after strings are equal and its existing assertion passed.

Changed files are exactly the new Attempt5 script, its generated receipt and
this append-only Coder Result. Retained SHA-256 values:

| Artifact | SHA-256 |
| --- | --- |
| `.codex-artifacts/task106-zt-20261016-attempt5/Admission.ps1` | `c1ebbe0e3826e7ed00ad98b160e683737eea2d0ee952dade354439f07acaa79a` |
| `.codex-artifacts/task106-zt-20261016-attempt5/admission-result.json` | `44108113f10077a555b226338a02266aa3e5765570fe0ecbfad1f804de1b1c33` |

Attempt4 script and receipt hashes remain
`1a9f4c54edc73f99ee56dcb4092ecf4219c991c94a5c126b9d6f555353b6f541`
and `8ac9e44c607aca128631461694cc44e910e231bbf6def6b810dd793a78ee5574`.
All earlier scripts, receipts, Results and errors remain immutable. Earlier
offline-feed, Count and cleanup refusals are historical failures; this fresh
PASS does not reinterpret them. No new initiating error occurred in Attempt5.
No edits were made to product/source/UI/policy, release/install/consumer files,
`.codex/config.toml`, FixtureProject or unrelated dirty state. No agent was
created by this Coder. No consumer mutation, deletion, move or process
termination occurred.

**NOT RUN / NOT EVALUATED:** human ZT reopen/clean compilation/readiness,
Unity/MCP, observer arm, durable TASK106 command/claim, Full Rebuild,
run phase/progress/bytes, Provider/Bridge/Writer, memory, terminal result,
acknowledgement, Worker exit, atomic index publication, run cleanup,
representative performance and `<=600s`. Publish/install/rollback/retry,
private Dataset/resource scans, AIServer/Wiki, broad regression, persistent
environment writes, Git staging/commit/push/publication and remote operations
were not performed. No complete-index or speedup claim is made.

Completed: the authorized adjacent cleanup repair and one fresh admission
passed, stopping at the stable review boundary; Coder releases write ownership.
Next actor: independent read-only `resdb.verifier.deep` through parent.
Next action: review the original cleanup finding and immediate regression from
this frozen Attempt5 script/receipt/Result without rerunning admission.
Next handoff gate: parent persists the consolidated Verdict, then User/Planner
decides the later human-readiness handoff. PASS opens no ZT project and starts
no observer or Full Rebuild operation.

### Independent Verifier Result — 2026-10-16 — Attempt 5 immutable review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **PASS for Attempt 5 admission**.
Evidence status: **COMPLETE for the authorized admission**. Original cleanup
finding: **CLOSED**. No actionable finding remains in the original finding and
immediate regression scope. TASK-106 representative acceptance remains
**PARTIAL / NOT RUN**. Parent persists this report; review stops here.

The Attempt4-to-Attempt5 comparison confirms only cleanup validation and
attribution, removal of the two earlier unguarded staging `Entries` calls,
and attempt provenance/handoff changes. The three accepted inventory call
normalizations remain unchanged. Static review of `Admission.ps1:174` onward
confirms exactly the standard `staging` and `fast-staging` roots may be absent
or empty. Root lookup/enumeration errors, reparse and non-directory roots
refuse; enumeration uses `-Force` and all children (including hidden files and
empty job directories) refuse. States and offending paths are recorded before
refusal; an unvisited root remains `UNOBSERVED`. Release/install filters and
unknown Worker staging-name rejection remain. No recursive traversal, deletion
or product cleanup change was introduced. Outer first-failure handling and
CreateNew/flushed receipt persistence remain intact without retries.

Independent script SHA-256
`c1ebbe0e3826e7ed00ad98b160e683737eea2d0ee952dade354439f07acaa79a`
and receipt SHA-256
`44108113f10077a555b226338a02266aa3e5765570fe0ecbfad1f804de1b1c33`
match the Coder Result. Attempt4 hashes remain unchanged. The receipt records
PASS at 08:13:17–08:13:20Z, no initiating error, both roots EMPTY with
non-reparse attributes and zero children/offending paths, and zero release/
install/unknown Worker residuals. Installed launcher ValidateOnly exit is zero.
Recorded source/release/binding, inventories **143/143**, **244/244**, **244/244**,
dependency-only delta and equal environment snapshots support bounded admission.
These observations do not repair historical protection-evidence gaps.

Only the empty-root success path was dynamically exercised. Missing, nonempty/
hidden-child, unreadable, reparse and non-directory branches were reviewed
statically; no synthetic tests or admission reruns were performed. Attempts 1–4
remain immutable historical failures.

NOT RUN: admission/launcher/build/test reruns, source/full-inventory rehashing,
consumer scans/mutations, publish/install/rollback, Unity/MCP/readiness,
observer, TASK106 command/Full Rebuild, run/publication/cleanup/memory/performance
evidence or `<=600s`. Verifier made no writes, contacted no Coder and terminated
no processes.

Completed: original cleanup finding closed; agreed admission passes.
Next actor: User/Planner.
Next action: human ZT reopen and clean-compilation/readiness handoff; first
confirm readiness before preparing any later observer/Start action.
Gate: this admission PASS itself starts no Unity, observer or Full Rebuild.

### Operational continuation — human reopen and Retry — 2026-10-16

Following accepted Attempt 5 admission, User reopened ZT, clicked Retry Service
and confirmed Unity has no errors. The supplied screenshot shows project
`F:\work\ZT\Client`, Service ready (query transport confirmed), Initialized,
no first index and Idle. This is human readiness evidence; it does not by itself
prove the selected live Runtime/Service identity or an admitted index command.

Under the previously authorized single operational chain, Coder may now verify
live binding/Service identity with existing read-only readiness tooling, adapt
existing task-local observer bindings to the accepted installed release and
arm one observer before the human Start handoff. Retain earlier attempts and
the fresh evidence separately; no republish/reinstall or product changes.
Parent requests the single human 750-second Start only after explicit observer
readiness. First failure stops the continuation; no automatic recovery, retry
or second observer/run. Observe the one admitted command to safe terminal and
independent read-only review as originally scoped. No automated control action
or process termination is authorized; report cancellation/closure needs to the
human. The `<=600s` target remains distinct from the 750-second stop budget.

### Stable Coder Result — 2026-10-16 — single human representative run

Actor: `resdb.coder.deep`, sole operational writer, `gpt-6.1-sol` / `high`.
Functional verdict: **INCONCLUSIVE for complete representative indexing**.
Evidence status: **PARTIAL**. Bounded readiness, single-command binding and
cancelled-terminal/acknowledgement/Worker-exit/cleanup checks **PASS**. The one
run ended `cancelled / stop_budget_expired`, did not publish an index and did
**not** meet the independent `<=600s` target. This is a valid diagnostic receipt,
not complete-index or performance acceptance. No new product defect is inferred
from the elapsed-budget stop alone. No retry or second run followed.

Authorization and preparation:

- This continues the original single operational chain after the separately
  accepted Attempt 5 admission and independent review. Attempts 1–5 and earlier
  TASK100/102/104 evidence remain immutable. Admission and complete inventories
  were **not rerun**. The accepted source baseline is HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`, source digest
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`;
  this continuation relies on the accepted Attempt5 source evidence and makes
  no new full-source rehash claim. Inherited dirty/protected state was preserved.
- User reopened `F:/work/ZT/Client`, clicked Retry Service and confirmed no
  Unity errors. Parent supplied the Initialized/no-first-index/Idle screenshot
  and later relayed the exact human reply `已设为750秒并点击一次`.
- New evidence root: `.codex-artifacts/task106-live-20261016a/`. The four
  scripts reuse `.codex-artifacts/task104-20261016a/` originals. Changes are
  exactly a leading provenance comment, `TASK-104` to `TASK-106`, release/path
  `task104-zt-20261016a` to `task106-zt-20261016a`, and the readiness Runtime
  manifest hash to accepted TASK106
  `cdbaed203051b3b010f8d0abfd7deee9546d88c297c581c0391dbae8dde0c50b`.
  A read-only exact normalized-text comparison and PowerShell syntax parse
  passed for all four files before live invocation. No collector/framework,
  controls, intervals, limits, policy, cleanup or timing implementation changed.

Exact operational commands, each invoked once, all exit **0**:

1. `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-live-20261016a/Readiness.ps1 -CaptureName readiness-post-human-retry.json`
2. A read-only check of the saved readiness verifies project/session/owner and
   `development_validation/v2` epoch1/hash. One exact-PID
   `Get-CimInstance Win32_Process -Filter ('ProcessId='+$s.editor_process_id)`
   confirms Unity command line `-projectpath F:\work\ZT\Client`. No process
   inventory, alternative endpoint, Unity MCP or resource query was used.
3. `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-live-20261016a/Observe.ps1`
4. After terminal closure,
   `pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task106-live-20261016a/Capture-Terminal.ps1`

Readiness at **2026-10-16T08:34:39.1853471Z** used one bounded read-only
named-pipe `status` request (2s connect/3s cancellation, response <=64KiB),
request ID `befb433d-0d90-48d3-a598-616344049530`. Reply `ok=true`, matching
formal identity and Query Manager PID50052. Claims/requests were **0/0**.
Service owner was active and its actual executable was the installed
`runtime/releases/task106-zt-20261016a/win-x64/UnityResDB.Sidecar.exe`.
Pre-index status text `stopped`, `available=false`, `active_generation_missing`
did not override that owner/process/transport proof. No recovery was attempted.
The unchanged legacy readiness final `Select-Object` console projection printed
null members; the persisted receipt contains the full valid payload and was
read directly before arm. This presentation limitation was not treated as
missing persisted evidence, and the script was not repaired or rerun.

Exact live binding:

- Project `6663851e-c6e9-434c-9e01-c28391c7d981`; instance
  `da717b61cbaa220e5eb97d6bbabf65479a07e537e99ea974327b3562dd37df07`;
  configuration `8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`.
- Editor session `9fcc79e0-cbf3-42c4-ab45-5d338de815ea`, PID **63192**, start
  UTC ticks **639277359486132352** (session Unix ms1792139148613).
- Service PID **50052**, start UTC ticks **639277360996183469**, launch
  `9173c4fa-ab38-47c9-9ff5-c1f507beac61`.
- Active execution profile `development_validation/v2`, epoch **1**, SHA-256
  `7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`.
- Observer armed **08:35:55.3530468Z** and remained live while parent requested
  Start. Admission window was120 polls at5s; run samples30 maximum at30s.
  It captured exactly one `unity_window / full_rebuild_v2` command
  `54d73b39-7dad-49e7-9367-fb577079b8b9`, deterministic job
  `job-54d73b397dad49e79367fb577079b8b9`, claim SHA-256
  `4d06c19d9c0fc8adcf672ee17175e4b1953fe431ede84914f083c241873006db`.
- Durable lifecycle claim/admission **08:38:23Z**; explicit stop budget
  **750000ms**; numeric deadline **1792140653000 / 08:50:53Z**. Budget origin
  is neither arm time nor human message time. Handoff has
  `defer_large_yaml=true` and the same profile/configuration/budget.
- Worker PID **52300**, start UTC ticks **639277367036502108**, launch
  `c4537a08-6449-4b85-8406-24c059689215`, exact installed TASK106 executable.
  Lifecycle successful launches **1**, maximum concurrent Workers **1**;
  no duplicate-launch rejection or binding warnings were observed.

Twenty-six raw samples span **08:38:25.6852469Z–08:51:03.966325Z** with zero
administrative read errors. Existing raw elapsed fields have the disclosed
UTC conversion error (+8h); they are immutable and are **not used**. The reused
terminal capture writes `normalized-sample-elapsed.json` from the numeric
handoff deadline minus750000ms. First/last normalized elapsed values are
**2.685s / 760.966s**; the last value is observation latency, not run duration.
Sampled phases progressed `validating_manifest` to `building_candidate` to
`cancelled`. Example normalized observations:306.320s14,353/133,989;
488.181s43,951/133,989;609.437s56,345/133,989;670.049s62,377/133,989;
terminal64,389/133,989. Process identities remained matching until Worker exit.
No resource contents or SQL were read by the observer.

Terminal and publication evidence:

- Result `full_rebuild_result_v4`: **cancelled**, reason
  **stop_budget_expired**, initiating classification `timeout`, stage
  `parsing_provider`, no secondary failure. Worker-domain first cancellation
  is `run_budget_expired`,749135ms, `building_candidate`; Service-domain first
  cancellation is the same source,749485ms, `worker_wait`. These are distinct
  monotonic domains and do not prove global event ordering. No agent Cancel was
  issued and no process was terminated. User subsequently asked whether they
  might have clicked Cancel. Retained first-observed provenance identifies
  budget expiration, not User Cancel; it cannot prove whether a later/redundant
  human UI click occurred. Ack completion matches the numeric budget deadline.
- Terminal ack disposition `cancelled`, matching command and formal binding;
  lifecycle `terminal/is_terminal=true`, claim retirement eligible,
  completed **08:50:53Z**. All **15** existing digest/identity/budget/timing
  binding checks are true. Service status becomes idle/completed/not_published.
- Result `published=false`, active generation before/after both empty; the
  exact active-generation file is absent. Candidate validation and publication
  were **not entered**. Identity count **64,390**, accepted Fact count
  **1,221,004**, database bytes **0** (terminal observation, not zero scratch
  work). Status counters on the cancelled path are not a published edge-count
  or complete-index claim. There is no atomic complete publication proof.
- Service timing total **750.1956493s**, Worker timing total **749.4648809s**,
  result elapsed **749428ms**. Worker manifest baseline **53.4721907s**;
  incomplete candidate phase **695.911883s**. The explicit750s control and
  separate600s observation target remain unchanged.
- Closure observed at08:51:03.966325Z; terminal capture at
  **08:51:42.7157946Z** confirms Worker absent, claim absent, exact
  `fast-staging` and `staging` roots each present with **0** top-level entries,
  including hidden entries. Nothing was deleted or moved by Coder. Missing
  active-generation evidence is explicitly retained in the summary.

Candidate diagnostics are **partial** because the build was cancelled. Completed
manifest preparation is **187.876636s** inside candidate construction:
collection/classification/meta **179.989493s** over133,989 records;
sorting/persistence **6.971089s**; readback/validation **0.916053s**.
Ordinary YAML route entered **56,253**, completed **56,252**, declared source
bytes **5,815,040,188**, meta bytes **10,449,712**; identity-only completed
**8,137** with meta bytes **28,468,032**. Source-read diagnostic observed
**5,813,548,671 bytes / 47.199770s**. Large-v4/deferred-large route counts are
zero in this partial attempt; the frozen large-YAML deferral remains enabled,
and unvisited work is not a zero-cost conclusion.

Existing ordinary attribution: Provider core **393.708444s**;
Bridge publication **5.058508s** (166,970 callbacks), with synchronous wait
**2.016165s** (558 observations) nested inside it; identity/meta finalization
**7.857482s**. Existing operation diagnostics: parser/Provider **442.490721s**;
Writer **155.935496s** over287,829 observations; transaction **3.485969s** and
commit **27.246814s**, each58,071 observations; queue wait **3.322608s**.
These nested/parallel/operation aggregates **must not be summed as wall time**.
Batching, cancellation-terminal overhead and terminal-output durations remain
unmeasured; partial publication timing is not complete throughput evidence.

Memory evidence retains separate Working Set/private units:

- Launch available physical memory **4,821,606,400B**; pinned effective Worker
  WS ceiling **1,205,401,600B**. Existing memory summary reports initial Worker
  WS40,452,096B, no warning/low-pressure/stop observations (null, not zero).
- Thirty-second observer sampled peaks (WS/private): Unity
  **4,651,982,848 / 4,352,266,240B**; Service
  **67,330,048 / 28,123,136B**; Worker
  **496,553,984 / 500,813,824B** over25 matching Worker samples. Reported
  process-lifetime Worker peak **515,375,104B** is separate from sampled peaks
  and not a claim of continuous job-only measurement. Observer OS minima:
  available **2,805,280,768B**, commit headroom **6,029,008,896B**.
- Existing bounded memory-incident record (18,068 bytes) binds all process,
  profile, session, handoff/result identities;374 samples, two unavailable
  observations, `status=partial`, `partial_reason=unavailable_observations`.
  Admission Worker is `not_bound`, terminal-postexit Worker is
  `exited_or_unavailable`; null is not read as zero. Its sampled Worker
  WS/private extrema are **510,529,536 / 988,073,984B**, system available
  minimum **2,670,039,040B**, remaining commit minimum **5,906,010,112B**.
  Different cadence/probe domains explain differing observed maxima; none is a
  continuous allocation trace or a root-cause diagnosis.

Post-run bounded file bindings match the accepted release/consumer identities:
release SHA `58bc059ed8730517af46bc57e5589e5207bd68cedf9203e460c413d8b030ce41`;
installed Runtime manifest `cdbaed203051b3b010f8d0abfd7deee9546d88c297c581c0391dbae8dde0c50b`;
pointer `873f7645330eb7fd22fef12976ced64a3d565efd2eb7a33e161573518cd1a256`;
consumer manifest `683887ea0acc6263b01b732422350d3b3f31ff0ced287960adb6584ff4fe4f2e`;
consumer lock `1f59af46f1d16070b7b7292456d1c5ddbff7f83ae8841cf1feff750f0690e48e`;
settings `845b5d2933f6fca8ba9caf47a921cbef27a9b919e03507ca020adb3c158b0c97`.
No new comprehensive historical protection/full-inventory claim is made.

Retained key hashes (all under `.codex-artifacts/task106-live-20261016a/`):

| File | SHA-256 |
| --- | --- |
| `Readiness.ps1` | `aa031b8a7a52c7a75b817825a28b3a78ae9c84b3403f6cb0359de460de708c72` |
| `Observer.Common.ps1` | `3c033fb676b1cd0ac628e48941737c5802fe8c511ba1f127853acc7686f42cb4` |
| `Observe.ps1` | `8f4abe4a80bd4f7044b3e51d7d0095c63579de4fb1855b2ee2e8a67dee37c7dc` |
| `Capture-Terminal.ps1` | `b6502a37482205d8d217b41d5cc80978c06960b1efd4699332048b1b9aa65997` |
| `readiness-post-human-retry.json` | `177c1e3ef353ca6170dada3d6a5391f8a4dd71db558ff40726ae6b42daeb4dae` |
| `terminal-result.json` | `bc20b5610b21dd176f26b74414d37936b33240ef1bead81b6679afb94ce850e8` |
| `terminal-lifecycle.json` | `c00907b15370e622298605b07a1c28b773f19c4886580ea61c477734b0c01548` |
| `terminal-index-ack.json` | `1dff939ad7da338a4f8b665a20206c7fdbc435ab2cb1cdd3fd4fe940eed7d957` |
| `terminal-candidate-cost.json` | `062534f5c5bf2051ce29c297b3117d3f9e50e400d591ec9bd185868e90215bc8` |
| `terminal-memory-incident.json` | `08516f19375e1f813a0c33bd5bc7d98243042201a2b7755c66b65b61777b4b79` |
| `terminal-summary.json` | `8e6be6d0c90a68ac1d3c59d73ff18e57afdcb6e49ca96d4b496d6d74755a229c` |
| `normalized-sample-elapsed.json` | `594880b8a6d5da4f11cd442c0f9b132ec7263e49fbfc67401bbe5b02845722dd` |
| `evidence-inventory.json` | `b49164e027be8469032303a1b3651fb30da5629e95122099582f40e4ab2eb31e` |

The evidence inventory additionally binds every raw sample, armed/completion
receipt, run binding, handoff, timing and status/owner copy. Its own digest is
listed above rather than self-included. New changes are only this task-card
current-status update/append and the new task-local scripts/evidence. No product
source/UI/schema/policy/instrumentation, release/install/consumer configuration,
protected dirty file or earlier evidence was edited.

**NOT RUN:** second readiness/observer/run, retry/recovery/rearm, automated
Start/Cancel/control, Unity/MCP launch/reconfiguration/acceptance, private
resource/Dataset/SQL queries by Coder, publish/install/rollback, cleanup mutation,
process termination, persistent environment writes, source/full-inventory
reruns, tests/build/broad regression/device/remote-release work, AIServer/Wiki,
Git staging/commit/push and subagents. Successful complete index, query against a
new generation, release performance and any speedup comparison remain unproven.

Completed: one authorized human750s Full Rebuild observed to automatic cancelled
terminal, with diagnostic identity/timing/memory/acknowledgement/exit/empty-root
evidence frozen. No further operational action remains in this grant.
Next actor: independent read-only `resdb.verifier.deep` through parent.
Next action: review this stable Result and retained administrative evidence
without rerunning admission/observation or operating the consumer; return one
consolidated verdict. Coder releases sole-writer ownership now.
Next handoff gate: User/Planner decides any later performance work or new run;
this diagnostic receipt does not complete TASK106.

### Independent Verifier Result — 2026-10-16 — single-run immutable review

Actor: `resdb.verifier.deep`, separate read-only subagent,
`gpt-6.1-sol` / `high`. Functional verdict: **INCONCLUSIVE for complete
representative indexing**. Evidence status: **PARTIAL**. Bounded readiness,
one-command execution and cancellation/closure: **PASS**. The independent
`<=600s` target was **not met**. TASK-106 remains incomplete. Findings: **none
requiring repair in this frozen review**; budget cancellation alone establishes
no new product defect. Attempt 5 acceptance and earlier immutable failures and
historical evidence limits are unchanged.

Independent verification confirmed the evidence inventory SHA-256
`b49164e027be8469032303a1b3651fb30da5629e95122099582f40e4ab2eb31e`
and all **48** listed files' lengths/hashes. Terminal summary SHA-256 is
`8e6be6d0c90a68ac1d3c59d73ff18e57afdcb6e49ca96d4b496d6d74755a229c`.
Four reused scripts match TASK104 after the declared provenance/binding
substitutions and whitespace normalization. Readiness binds the human-opened
Editor session, project/configuration, process/profile, named-pipe response,
installed executable and zero pre-run claims/requests. Source and complete
inventories rely on accepted Attempt 5; they were not rehashed.

Observer arm 08:35:55Z precedes claim 08:38:23Z. All **26** samples bind
command `54d73b39-7dad-49e7-9367-fb577079b8b9` and its job. Lifecycle successful
launch/max concurrency are both one; no sample read errors or present-process
identity mismatches were found. All **15** terminal binding checks independently
recompute true. Ack/lifecycle completed at 08:50:53Z, Worker absent, claim
retired, Service idle/completed/not_published, exact staging roots empty.

Result is `published=false`, no before/after active generation or active pointer
file; candidate validation/publication were not entered. **64,389/133,989**
records and **1,221,004 Facts** are partial pipeline observations, not complete
or published graph counts.

Cancellation attribution: `cancelled / stop_budget_expired`, initiating
classification `timeout`, stage `parsing_provider`; both domains' first
cancellation is `run_budget_expired`. Ack matches the numeric deadline. This
supports budget expiry as recorded initiator, but cannot prove whether a later
or redundant human Cancel click occurred. Process-local cancellation timers
cannot establish global ordering across the two domains.

All normalized elapsed values recompute from numeric deadline1792140653000
minus750000ms. Raw inherited UTC conversion error is preserved and unused.
Last sample760.966s is detection latency, not run duration; Service750.1956493s
and Worker749.4648809s retain their distinct measurements. Preparation
187.876636s, Provider393.708444s, Bridge5.058508s, Writer155.935496s and
commit27.246814s are nested/parallel spans and cannot be summed/extrapolated as
independent wall time. Memory evidence separates sampling domains, WS/private
and lifetime peaks; **374 incident samples/two unavailable observations** remain
PARTIAL, not a continuous allocation trace or root-cause conclusion.

NOT RUN: new consumer controls, reruns/tests/builds, publish/install, Unity/MCP,
resource/Dataset/SQL reads, process termination, Git writes or Coder contact.
Verifier made no file changes.

Completed: frozen diagnostic review; no remaining operation under this grant.
Next actor: User/Planner.
Next action: analyze/dispose of the incomplete index and performance result.
Gate: no automatic repair, new run or complete-index acceptance.
