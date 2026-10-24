# TASK-098: Development Project Control UI cleanup

## Status

DONE

- Parent task: `none`
- Active actor: none; User accepted the remaining UI noise as a deferred
  follow-up and closed this development UI task.
  Single run, independent terminal review and human terminal screenshot received.
  Source repair and deployment review PASS / COMPLETE; original FOLLOW-UP CLOSED.
  One stale historical action-message presentation item is recorded below and
  is intentionally deferred for a future UI task.
- Combined operational acceptance: UI and accepted TASK-097 are included in the
  same `task098-ui097-20261015a` Package/Runtime release installed into ZT. Consumer
  compilation/readiness and cancelled terminal UI are observed; TASK-097 production
  diagnostics captured. No complete index or performance acceptance was achieved.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: presentation crosses readiness, command lifecycle, prior
  generation availability and cancellation; preserve their separate authorities.

## Objective

Implement the accepted [Development UI Cleanup v1](../contracts/development-ui-cleanup-v1.md)
without expanding into formal release UI. Make Project Control usable for the
next bounded ZT diagnostic acceptance, together with TASK-097 phase attribution.

## Scope

- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs`.
- Small directly needed presentation helpers under the same Editor/Control
  directory, with Unity metadata if new files are needed.
- Focused presentation/state tests in existing test infrastructure when they
  materially verify state mapping. Direct test wiring may change only if needed;
  do not make production depend on test implementations.
- This task card, the UI contract implementation-status note and roadmap entry.
  Do not edit other task results, historical receipts or TASK-097 source.

## Constraints

- Preserve existing action entry points, identity, schema, readiness authority,
  command admission, memory/stop policy, publication, recovery and query authority.
- Shared Project / Service / Index / Operation summary; keep five existing tabs.
  Index carries progress, budget, action/recovery explanations and Cancel.
- Service transport readiness is distinct from coordinator stopped/idle/running.
  Existing active index availability is distinct from a rebuild outcome.
- Published but terminally unclosed work must never be presented as completed.
- Fold technical configuration into Advanced/Diagnostics without removing existing
  confirmations or altering the selected execution profile or large YAML policy.
- Do not create new polling, logging, telemetry, readiness controllers or protocols.
  Use existing authoritative observations; unknown timing/status stays unknown.
- Do not hardcode a 750s default or conflate elapsed Service uptime with job time.
- Preserve every pre-existing dirty change and protected local consumer state.
- Coder is sole writer; subsequent Verifier is read-only on the stable result.
- No Unity launch/MCP actions, real/private resources, operational Rebuild, package
  release/install, process termination, environment registration, Git publication,
  AIServer Memory/Wiki, or broad regression under this grant.

## Non-goals

- Formal release UI visual design/accessibility overhaul (deferred contract TODO).
- TASK-097 metric or indexing changes, performance optimization, live acceptance.

## Acceptance Criteria

- [ ] Shared summary exposes readiness, independent index availability and operation
  state on every tab, with a discoverable next action and clear unknown state.
- [ ] Setup folds technical details; Index is the main testing page; Status retains
  diagnostics; MCP retains registration; Query explains absent/unconfirmed baseline.
- [ ] Idle work never says discovering; transient Retry acknowledgement gives way
  to observed readiness; failures remain locatable.
- [ ] Disabled control actions have adjacent specific reasons. Existing matching
  unfinished-claim cancellation remains usable when Service status is absent.
- [ ] Phase progress uses actual record units; elapsed/remaining budget uses existing
  admitted command origin/deadline, or explicitly states unavailable. No fabricated ETA.
- [ ] Cancel request, terminal cancellation/failure, published/recovery-pending and
  complete publication/convergence remain distinct; prior baseline remains separate.
- [ ] Bounded source checks cover changed Editor code/state mapping, with actual
  compile/test provenance disclosed. No Harness PASS is mislabeled Unity acceptance.
- [ ] Independent frozen-scope review completes; combined TASK-097/UI operational
  acceptance remains explicitly pending until the later authorized deployment/run.

## Gate Classification

- Functional hard gates: accurate state display, existing action authority and
  admission preservation, changed-source compile health and applicable focused checks.
- External prerequisites: no live Editor required for source work; disclose when
  an available offline check cannot compile the changed Unity Editor surface.
- Evidence warnings: visual interaction, consumer compile, release/install and
  real TASK-097 measurements remain pending combined operational acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Use the smallest existing offline compile/check path that includes the changed
  Editor surface and any meaningful focused state-presentation checks. Record exact
  commands, included sources and limits. Do not launch Unity to manufacture evidence.
- In-scope allowance: routine compile/wiring/fixture corrections without individual
  approval; at most two focused validation runs, each no longer than ten minutes.
  Stop on a contract conflict, protected-state impact or unresolved functional failure.
  Preserve any failed run evidence; no broad suite or TASK-097 rerun merely for layout.
- Stable Coder result triggers the declared read-only Verifier automatically.
  Verifier checks contract, core test flow, direct regression and stated evidence once;
  no independent rebuild/rerun or broader audit. Findings return to User/Planner.

## Result

Coder appends changed files, exact checks and outcomes, unresolved limitations,
source identities of changed files and NOT RUN. Do not claim live UI or performance
acceptance. Verifier returns its report for Planner to append.

## Next

- Actor: Coder
- Action: implement this bounded UI cleanup and self-check; release writer for
  automatic independent review. After source review, prepare one combined
  TASK-098 UI + TASK-097 operational acceptance scope without executing it.

## Coder Result - 2026-10-15 - bounded source slice

Profile: `resdb.coder.deep`. Execution mode: `subagent`. Writer is released;
no further implementation or validation is running. Base HEAD:
`f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. The checkout was already extensively
dirty, including the existing Project Window. Those changes were retained;
this Result identifies complete current-file hashes, not a claim that the whole
HEAD-to-worktree diff belongs to TASK-098.

Functional verdict: `INCONCLUSIVE` (source compile PASS; focused assertion
execution unavailable within the two-run allowance).
Evidence status: `PARTIAL`. No product state-mapping assertion failure was
observed, and no state-mapping fixture PASS is claimed.

### Implemented scope

- Shared readable project path and independent readiness / index availability /
  operation summary on all five tabs, with next action, Retry Service and visible
  binding/Service/status/request failures. Retry submission acknowledgement is
  transient; existing Supervisor observations remain the readiness authority.
- Setup keeps explicit initialization; its technical binding, large YAML and
  execution-profile configuration moves into collapsed Advanced / Diagnostics.
  Existing profile and MCP confirmations and control entry points remain.
- Index presents phase-labelled record counts, configured and matching admitted
  finite budgets, cancellation request versus terminal outcome and published
  recovery. The existing Editor status/claim exposes neither durable lifecycle
  origin nor authoritative stop deadline, so elapsed/remaining budget explicitly
  stays unavailable. Request CreatedUtc and Service uptime are not job clocks.
- Prior active generation remains separate from rebuild failure/cancellation.
  Published with pending completion or an unfinished matching claim is not
  Full Rebuild complete. A new queued command does not inherit an old terminal
  success. Zero/idle progress does not invent discovery, percentage or ETA.
- Adjacent disabled-action explanations cover initialization, Index controls,
  settings/profile requests, MCP and Query. Matching unfinished-claim Cancel
  keeps its original no-ready/status-required admission. Query baseline absence
  and unconfirmed observation have explicit explanations without changing the
  Query Manager's authoritative admission.
- Added one read-only presentation helper and 14 pure NUnit fixtures in the
  existing Editor test tree. No production protocol/schema/Runtime or TASK-097
  implementation was changed.

### Changed files and SHA-256

Package paths are relative to `Packages/com.rice.unity-resdb/`:

| File | SHA-256 |
| --- | --- |
| `Editor/Control/UnityResDBProjectWindow.cs` | `794201b63ab6cb832cb77241a03047a81352c6a944a250a14b914b2355fc006d` |
| `Editor/Control/UnityResDBProjectPresentation.cs` | `375cf9a7380c7e4622987ada0fa52f7a258a7ea59a9c89516df129b36d58d3a4` |
| `Editor/Control/UnityResDBProjectPresentation.cs.meta` | `2c535d10684d47d4381ad6787b13242b3a52e885f71329a31c72b4528b3b712f` |
| `Tests/Editor/ProjectControlPresentationTests.cs` | `15c8bde4150822e60d6c813e8680f5091176a6c09d2d9ed426050f89b7cbd5eb` |
| `Tests/Editor/ProjectControlPresentationTests.cs.meta` | `224f2c643bd6104fcd2710bd40954ac81e77f2e44f129afd0b1519ba09ca0a73` |

Documentation: this task card, the implementation-status note in
`docs/contracts/development-ui-cleanup-v1.md`, and the appended TASK-098 source
snapshot entry in `docs/ROADMAP.md`. Documentation digests are reported in the
completion handoff after this Result is saved (avoids a self-referential hash).

Owned ignored check material remains under `.codex-artifacts/task098-source-check/`:
`EditorCompile.csproj`, `PresentationChecks.csproj`, `Directory.Build.props`,
`NuGet.Config`, `global.json`, `RunChecks.cs`, `Check.ps1`, isolated build outputs,
process-local SDK cache/home and immutable attempt logs. No consumer/Fixture
configuration or generated project file was rewritten for this validation.

### Exact bounded checks and outcome

1. `& ./.codex-artifacts/task098-source-check/Check.ps1 -Attempt 1`
   exited 1 in 8826 ms. Restore succeeded; temporary compile wiring included
   both the full `Managed/UnityEditor.dll` and modular Unity API assemblies.
   Build reported 15 CS0433 duplicate-type errors, 0 warnings; no fixture ran.
   `attempt-1.log` retained only the PowerShell transcript, not native build
   stdout; `attempt-1-failure.md` preserves that limitation, initiating error and
   exact outcome. Native diagnostic output was returned in the tool call.
2. Corrected only the temporary reference wiring to the same modular reference
   layout used by Unity's generated project, then ran
   `& ./.codex-artifacts/task098-source-check/Check.ps1 -Attempt 2`.
   Build succeeded with 0 warnings / 0 errors. All 61 CURRENT repository
   `Editor/**/*.cs` sources were included, including the changed Window/helper;
   target `netstandard2.1`, C# 9, `UNITY_EDITOR;UNITY_EDITOR_WIN;UNITY_2022_3_OR_NEWER`,
   SDK 10.0.300 and the real installed Unity 2022.3.47f1
   `Editor/Data/Managed/UnityEngine/*.dll` references. No validation-Harness
   define, Unity stub, installed release source or Fixture generated csproj
   substituted for those current sources. The fixtures also compiled against
   that assembly, using the installed Unity NUnit framework.
   The net10 console invocation of all 14 `[Test]` methods then failed before
   assertions with `System.TypeLoadException: Could not load type
   'System.Runtime.Remoting.Messaging.CallContext' from assembly 'mscorlib'`.
   This is an offline NUnit/framework runtime mismatch, not a reported assertion
   verdict. Overall exit 1, 8586 ms; two focused validation runs used, no retry.

Both scripts call the existing shared `Invoke-ResDBIsolatedDotNet` /
`Invoke-ResDBToolchainEnvironment` guard. It forces
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before the SDK version query, compares
raw User/Machine persistent environment before/after success/failure and restores
original process variables. Each invoked SDK entry's comparison passed. SDK
home/cache stayed task-local; no persistent environment write was requested.
Exact SDK arguments and included-source globs are preserved in the projects
and `Check.ps1`. A .NET offline compile with real Unity references is source/API
evidence; it is not compilation performed by the Unity Editor or Unity acceptance.

Immutable local evidence hashes:

| Artifact under `.codex-artifacts/task098-source-check/` | SHA-256 |
| --- | --- |
| `attempt-1.log` | `659fb67b55ed120808d67933069e34d8f699c3ebbb09bd0c9a3c930b4aa1f1358` |
| `attempt-1-failure.md` | `4bffa9afb3c080bcd9dc606709bf42fff7d3caf90bf89580dc5d995b01637d6d` |
| `attempt-2.log` | `d86ca9d4ad1281161382650f1a513d138342cedc52aec2710c93b48632122c2a` |
| `attempt-2-build.log` | `24b417a51f94ab7620f0be7f3e1560d6a0ed44391bbe786a0f46d03019e4a44e` |
| `attempt-2-checks.log` | `82c58b0ca38173093dba8c931d08dc35cd01e08f934cd98d0ab4db6bf007150` |
| `bin/editor/netstandard2.1/RiceWithoutIce.UnityResDB.Editor.dll` | `ff30232c0761ae2239720ae5a4e537c4b368b4ef2af0d86024feac4a6c220863` |
| `bin/tests/net10.0/RiceWithoutIce.UnityResDB.Editor.Tests.dll` | `e8d040659a8555929bd07f4b2bb86ca3420a5694196d65e0daddc669ee90564f` |

### Limits and handoff

No extra check beyond the two allowed runs was attempted. The stable fixture
source and compiling Editor snapshot are available for the declared independent
read-only review. User/Planner must decide any additional bounded offline
fixture-run allowance; Coder did not silently extend it. UI interaction,
consumer compilation, Unity Test Runner/NUnit in Unity, transport/runtime
behavior, performance and combined release acceptance remain unproved.

NOT RUN: Unity launch, MCP, BatchMode, UI automation or alternative Unity host;
private/real resources or operational Rebuild; TASK-097 checks; release/publish,
install, consumer activation; process termination; environment registration;
AIServer Memory/Wiki; broad regression; stage/commit/push. Existing dirty/local
state was not cleaned, reverted, staged or published.

Completed: frozen development UI source and real-API offline Editor compile;
focused fixture execution remains INCONCLUSIVE after the two bounded runs.
Next actor: Verifier (read-only), with User/Planner deciding the remaining check
allowance and later combined operational acceptance.
Next action: review this stable frozen-scope snapshot once, return findings
consolidated to User/Planner, and keep TASK-098 UI + TASK-097 deployment/run pending.

## Independent Verifier Result - 2026-10-15

Profile: `resdb.verifier.deep`; execution mode: `subagent`. Review was read-only,
against the stable Coder snapshot and existing evidence. No build/test rerun.

Functional verdict: `INCONCLUSIVE`. Evidence status: `PARTIAL`.
Source review: no BLOCKER; one FOLLOW-UP requiring User disposition.

FOLLOW-UP: `UnityResDBProjectPresentation.cs:54` can return Full Rebuild complete
before checking `observationError` at line 62. With an existing published/completed
status but a request/claim read failure returning null, claim convergence is
unconfirmed although the summary can report completion. The read error is visible
above and control authority is unchanged. Recommended correction: require the
relevant request/claim observations to succeed before displaying completion, and
cover that state mapping. This is an exceptional-observation presentation risk,
not a release BLOCKER under the agreed review boundary. No repair, deferral or
risk acceptance has been selected for the User.

The shared summary, configuration folding, absent-baseline explanation, existing
actions and confirmations were confirmed. Service, prior generation and operation
are separate. Matching unfinished-claim cancellation does not require Service
readiness or status. Normal readable observations distinguish cancellation request,
terminal result, publication/recovery pending and complete convergence. Status and
claim do not expose authoritative job origin/deadline; timing stays explicitly
unavailable without using Service uptime, request creation time or a 750s default.

Three declared source hashes and seven declared evidence/artifact hashes match.
Existing projects/logs support compilation of all 61 current Editor sources and
14 fixtures using real Unity 2022.3.47f1 API references, zero warnings/errors.
All 14 fixtures encounter the NUnit CallContext dependency failure at assertion
infrastructure; no fixture PASS or product assertion failure is established.
Attempt 1's missing native transcript coverage remains explicitly disclosed.

NOT RUN: test/build reruns, Unity/MCP, real/private resources, deployment, process
operations, consumer compilation, live UI interaction, TASK-097 rerun, combined
release/install/operational acceptance. Verifier did not write files, contact
Coder or expand the review. Planner persisted this returned report.

Completed: frozen-scope source and evidence review; no BLOCKER, one FOLLOW-UP,
and focused assertion evidence unavailable.
Next actor: User/Planner.
Next action: obtain User disposition of the FOLLOW-UP and decide bounded focused
validation completion, then prepare a single combined TASK-098 UI + TASK-097
release/install/consumer acceptance. Do not treat source compilation as live PASS.

## Authorized continuation - 2026-10-15

User accepted the proposed FOLLOW-UP repair and focused-check completion and
explicitly requested combined deployment: "同意 一起部署". Earlier results remain
immutable. Execute the following stages serially, keeping one writer at a time.

### Source repair and focused recheck

- Correct only completion presentation when relevant request/claim observations
  fail, and add the adjacent deterministic state-mapping fixture. Keep the error
  visible and the existing commands/admission/authority unchanged.
- Fix the task-local offline test runtime compatibility. A compatible real NUnit
  framework/runtime is allowed for the ignored check harness; do not replace real
  assertions with stubs, weaken assertions or change production dependencies.
- Up to two additional bounded offline validation runs, at most ten minutes each,
  with routine compile/wiring corrections inside this grant. Compile the actual
  current Editor sources using real Unity API references and execute the focused
  presentation fixtures; preserve Attempts 1/2 and all new output.
- Then independent read-only Verifier rechecks the original FOLLOW-UP, immediate
  regression and updated evidence only. No new comprehensive review or rerun.

### Combined local release and deployment

- After the stable repaired source and focused evidence pass recheck, publish
  one immutable workspace-local Package/Runtime release containing TASK-098 UI
  and the already accepted TASK-097 phase attribution. Use the existing publisher
  and distribution validation. Do not rerun unrelated suites merely for layout.
- Target consumer is `F:\work\ZT\Client`. Recheck exact project/process ownership
  and that Unity and owned indexing work are not active before changing install.
  Other projects/processes remain untouched. If ZT is open or ownership is unclear,
  wait for the user to close it; do not terminate processes to obtain admission.
- Install the same prebuilt release with its packaged installer and activate it;
  switch only the ResDB local UPM package reference through the existing supported
  installation flow. Preserve old release bytes, consumer settings, queue,
  databases, logs and historical evidence. Record attributable backups for changed
  package/pointer configuration; no broad cleanup or generated-state reset.
- Verify package inventory, Runtime manifest/pointer and installed release
  identity. An independent read-only deployment evidence review follows a stable
  installation result. Record exact stage outcomes and NOT RUN separately.
- This grant covers local release/install/activation, not Git commit/push, remote
  publication, Unity launch, automatic Initialize/Retry or an automatic Full
  Rebuild. User reopens ZT and confirms compilation/readiness before live actions.
  Combined UI + TASK-097 interaction/diagnostic acceptance stays pending that
  human handoff; no historical 750s run is silently repeated.

No persistent User/Machine environment writes; all SDK/build/publish entry points
use the existing guarded tooling. Stop for a contract conflict, protected-state
impact, unresolved source failure or failed release/install. Report once with
the evidence and the next required user action instead of an automatic retry.

## Repair Coder Result - 2026-10-15 - Attempts 3/4

Profile: `resdb.coder.deep`; execution mode: `subagent`. This executes only the
source repair and focused recheck portion of the authorized continuation.
Writer is released; no source/check process is active. Release/deployment waits
for the declared independent narrow recheck and subsequent parent dispatch.
Earlier Coder/Verifier Results and Attempt 1/2 artifacts are unchanged.

Functional verdict: `PASS` for this source repair and focused fixture stage.
Evidence status: `COMPLETE` for that bounded stage; Unity/consumer/live acceptance
is still `DEFERRED`, and combined deployment has not started.

### Exact repair scope

- Moved the `observationError` presentation check ahead of the successful
  published/completed branch. Relevant control-read failure now displays
  `索引已生效，终态收敛未确认 / control observations unavailable`, retaining
  the known publication without asserting claim convergence. Existing failure,
  cancellation, queued-work and recovery presentations, command authority and
  control submission are unchanged.
- Added only `PublishedCompletedButControlObservationFailedKeepsConvergenceUnconfirmed`
  to the existing presentation fixture. It checks unconfirmed wording, absence
  of Full Rebuild complete, separate available generation and normal completion
  wording after the same observations succeed. The original 14 fixtures remain.
- Fixed only task-local offline NUnit compatibility/reference resolution in a
  NEW ignored `.codex-artifacts/task098-repair-check/` harness. No package
  production/test dependency or installed consumer configuration was changed.
  All assertions use real NUnit; no assertion shim or weakened assertion exists.
- Updated the contract implementation-status note, appended the repair roadmap
  entry and this Result. No Window, schema, protocol, Runtime, TASK-097 source,
  consumer configuration, Unity state or external process was changed.

Changed package source SHA-256 (relative to `Packages/com.rice.unity-resdb/`):

| File | SHA-256 |
| --- | --- |
| `Editor/Control/UnityResDBProjectPresentation.cs` | `9894143b49e4b9590193f88106e7b1edb694f20156be0740a700f10a7fdc4ae2` |
| `Tests/Editor/ProjectControlPresentationTests.cs` | `b5dd6fe995e91cc87e5a3fee473d22f114682c62dc1482e53641a50c0f54896d` |

Unchanged Window hash remains
`794201b63ab6cb832cb77241a03047a81352c6a944a250a14b914b2355fc006d`.
Metadata is unchanged. Final hashes of this task, UI contract and roadmap are in
the completion handoff after saving this Result, avoiding self-referential hashes.

### Bounded compatibility and validation evidence

Official NUnit 3.14.0 was acquired only into the task-local dependency directory
from `https://api.nuget.org/v3-flatcontainer/nunit/3.14.0/nunit.3.14.0.nupkg`.
Package size is 1318234 bytes; SHA-256
`0ae3ffab91e8bcf59f016dc2b72fd0c518bb5698f2909dd30cbab94c4348e8a6`.
Its real `lib/netstandard2.0/nunit.framework.dll` SHA-256 is
`d0332e30ba73e560288eadbefdf0f494ece6731e07cd85367585291a6837d834`.
No persistent dependency installation or production reference was introduced.

1. `& ./.codex-artifacts/task098-repair-check/Check.ps1 -Attempt 3`
   exited 1, 7859 ms. Both Editor and focused fixture build succeeded with zero
   warnings/errors. Despite the netstandard2.0 HintPath, MSBuild's default
   candidate-file search selected the sibling official net35 NUnit variant.
   All 15 invocations failed at assertion infrastructure with missing
   `System.Runtime.Remoting.Messaging.ILogicalThreadAffinative`; no product
   assertion failure or fixture PASS is established for Attempt 3.
   The preserved AssemblyReference cache and loaded binary hash
   `06b1f4b74a70e677642196a34e6ddb0c9b91ba4435ca715dbcbdf9d551336de4`
   attribute the exact mismatch. `attempt-3-failure.md` records it.
2. Corrected the task-local project to disable default candidate items and use
   HintPath/raw-file reference search, with separate Attempt 4 obj/bin paths.
   `& ./.codex-artifacts/task098-repair-check/Check.ps1 -Attempt 4`
   exited 0, 7350 ms. Build: zero warnings/errors. Before invocation, the script
   asserted the selected runtime framework hash equals the official
   netstandard2.0 DLL above. All 15 fixture methods passed their REAL NUnit
   assertions, including the original finding and immediate regression.

Both builds compile all 61 CURRENT repository `Editor/**/*.cs` files, including
the actual changed helper and Project Window, with installed Unity 2022.3.47f1
`Editor/Data/Managed/UnityEngine/*.dll` API references. Target: netstandard2.1,
C# 9, `UNITY_EDITOR;UNITY_EDITOR_WIN;UNITY_2022_3_OR_NEWER`; SDK 10.0.300.
No Harness production define, Unity/API stub, installed release source or
Fixture generated project replaces that Editor surface. The tests compile into
a net10 offline runner that references this real Editor assembly and directly
invokes only the focused `[Test]` methods. The runtime logs its real NUnit
assembly/version/path. This is offline source/API and deterministic fixture
evidence, not execution by Unity Editor/Test Runner or consumer acceptance.

The existing shared SDK guard forces `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`
before each version query, restores process environment, and verifies unchanged
raw persistent User/Machine environment on each SDK invocation. All four SDK
entries across Attempts 3/4 passed that guard, including the failed test entry.
No persistent environment writes, external process operations or broad checks
were requested. Both allowed continuation runs were used; no further run.

### Stable evidence identities

All paths below are relative to `.codex-artifacts/task098-repair-check/`.
Attempt 3 obj/bin remains at its original path; Attempt 4 uses separate paths
so the failed framework-resolution artifacts were not overwritten.

| Artifact | SHA-256 |
| --- | --- |
| `attempt-3.log` | `bb39280290da1ad40d78d8357765c8f82211ab577f563638957ba1ffcda2d839` |
| `attempt-3-build.log` | `dbbf563b626c6f96bd4d0dd0640c3ef3636a5dcefc06211b7d4473f83c476a82` |
| `attempt-3-checks.log` | `0ba39f7e4e3aeb22f9176754a81aed2a22597ea71d44dfc9dbe5d3187be01d3e` |
| `attempt-3-failure.md` | `af5a87b522c1151a176a4de14fb9338ded07a91465b74128e7df9e6e714d1ec2` |
| `attempt-4.log` | `55690f70c6b292a6c9671daaae88c78b4fb51c189ba9212d91701157306bdb93` |
| `attempt-4-build.log` | `e32ebbb39a6f7fe14586fcf8bcbdd4e006de660df29bb0cd5b6af5f94a6bd604` |
| `attempt-4-checks.log` | `ab913c67edc965fea6dde6e2cd3e2b708538f0646165ccacffc22da01f879bd6` |
| `bin/attempt-4/editor/netstandard2.1/RiceWithoutIce.UnityResDB.Editor.dll` | `08c972f298023a18ddc2b2b3ebf3b061f2036f27d40f781b7db7785297080494` |
| `bin/attempt-4/tests/net10.0/RiceWithoutIce.UnityResDB.Editor.Tests.dll` | `c9bc9da0cc5b7494f44648aaae35c53aaddf8ddec62879a17f99b73e162085e9` |
| `Check.ps1` | `c7f129ec296b08651286324f4cc0706d45c75dd88b4ea85263c4ce0346a1b7b1` |
| `EditorCompile.csproj` | `269a735c7310a33a16498323589346bc78911a8a37e4baa27852573f1d612eb0` |
| `PresentationChecks.csproj` | `934ac83cf93adfbcbe23ec71520a8c1e3a8c4eedbf2c15684f2f6be058a7a5b7` |
| `RunChecks.cs` | `84dd9c00da266a34ab5b3919347b23034156c903a289ba2a4211fa4ea591c85c` |

Additional task-local wiring: `Directory.Build.props`, `NuGet.Config`, pinned
`global.json` and isolated process SDK home/cache. Logs are bounded: Attempt 3
build/check 687/15536 bytes; Attempt 4 build/check 707/1150 bytes. No earlier
task098-source-check artifact was modified or regenerated.

NOT RUN: Unity launch/MCP/BatchMode or alternative Unity host; real/private
resources; operational Full Rebuild; TASK-097 rerun; release/distribution build,
install/activation or consumer mutation; process observation/termination;
persistent environment registration; AIServer Memory/Wiki; broad regression;
Git stage/commit/push. Earlier dirty/local/protected state was retained.

Completed: original presentation FOLLOW-UP repaired; actual Editor offline
compile and all 15 real NUnit focused methods PASS in Attempt 4.
Next actor: Verifier (read-only, narrow repair recheck).
Next action: recheck only the original observation-error finding, adjacent
regression and stated evidence once, then return the result to User/Planner for
the authorized combined TASK-098/TASK-097 local release/deployment stage.

## Independent Repair Recheck - 2026-10-15

Profile: `resdb.verifier.deep`, read-only narrow recheck. Functional verdict:
`PASS`; evidence status: `COMPLETE` for source repair/focused checks only.
Original FOLLOW-UP is CLOSED; no immediate regression or new BLOCKER found.

The presentation now processes observation errors before completion. Published
work with failed control observations says index effective/convergence unconfirmed
and does not claim Full Rebuild complete. The new fixture covers that wording,
absence of a completion claim, separately available generation, and completion
after successful observations. The original 14 fixtures remain unchanged.

Repair source, unchanged Window, declared logs/projects/runner and artifact hashes
match. Attempt 4 wiring, real NUnit DLL, runner and logs establish real-API offline
compilation of all 61 current Editor sources, zero warnings/errors, and 15/15
real NUnit assertions PASS. Attempt 3 remains preserved with independent output;
the compatibility correction is task-local and adds no production dependency.

NOT RUN by Verifier: tests/builds, writes, Unity/MCP, real resources, consumer
operations, publish/install or contact with Coder. Unity/Test Runner, consumer
and joint live acceptance remain DEFERRED. Parent persisted the returned report.

Completed: original finding closed and focused-check evidence confirmed.
Next actor: Coder.
Next action: execute the already authorized combined TASK-098 UI + TASK-097 local
release/install after fresh ZT closed/ownership checks; stop before user reopen
and do not start indexing.

## Deployment Coder Result - 2026-10-15

Profile: `resdb.coder.deep`; execution mode: `subagent`. This executes ONLY the
already authorized combined TASK-098 UI + TASK-097 local release/install stage,
after the independent source repair recheck PASS / COMPLETE. Source/test/policy
files are unchanged in this stage. Writer is released; no deployment/check process
is active. Earlier Results, Attempts 1-4 and all previous releases remain intact.

Functional verdict: `PASS`; evidence status: `COMPLETE` for local publishing,
distribution verification, installed filesystem binding and preservation checks.
Deployment review is next. Human Unity compile/readiness, UI interaction, live
Service behavior and TASK-097 diagnostics are `DEFERRED`; TASK-098 remains DOING.

### Single release and exact consumer target

- Release ID: `task098-ui097-20261015a`, version `0.3.0-preview.1`, win-x64.
- Immutable release root:
  `G:\RiceProgram\UnityResDB-clean\dist\0.3.0-preview.1-task098-ui097-20261015a`.
- Installed Runtime:
  `F:\work\ZT\Client\Library\ResDB\runtime\releases\task098-ui097-20261015a\win-x64`.
- `Packages/manifest.json` ResDB value and the matching `packages-lock.json`
  ResDB version changed from `task096-zt-20261014a` to the same new local release
  path using `apply_patch`. Raw-text comparison against attributable backups
  proves each file has ONLY that one reference replacement, including retention
  of the manifest's mixed newline layout and the lock's LF layout.
- Active Runtime pointer targets `releases/task098-ui097-20261015a/win-x64` and
  binds the same manifest hash. Launcher exactly matches the packaged launcher.
  The installer did not start the Runtime; launcher was invoked with `-ValidateOnly`.

### Admission, preservation and stage results

Task-local driver: `.codex-artifacts/task098-deploy-20261015a/Deploy.ps1`.
All three stages use the explicit bundled PowerShell 7.6.5 / .NET 10.0.11 host:
`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/native/powershell/pwsh.exe`,
with `-NoLogo -NoProfile -NonInteractive -File <driver> -Stage <stage>`.
Each stage ran ONCE; no failed operational attempt or retry occurred.

| Stage | Existing entry point / bounded outcome | Exit | Elapsed |
| --- | --- | --- | --- |
| Publish | Existing `Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task098-ui097-20261015a`, including its existing `Verify-Distribution.ps1`; complete Package/Runtime inventories passed | 0 | 83211 ms |
| Install | This release's `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot F:\work\ZT\Client -Activate`; immutable Runtime installed and activated | 0 | 3782 ms |
| Verify | Read-only exact package/lock, release/pointer/launcher and protected-state verification; installed launcher `-ProjectRoot F:\work\ZT\Client -ValidateOnly` | 0 | 2015 ms |

Fresh read-only ownership/process and quiescence admission passed before each
stage, with an additional admission immediately before installation. No target
Unity, Sidecar, Service or owned indexing process was active. Existing lock files
were opened read-only/exclusively without creating or changing them; requests,
claims and worker staging were empty/absent; stored status was terminal/stopped.
Unrelated miniGame Unity/import workers, Fixture Sidecars and dotnet hosts were
identified and left untouched. No process was stopped to obtain admission.

Publisher checked the complete current Package source/lock inventory unchanged,
preserved all 14 previous release manifest hashes, and validated all 143 Package
files and 244 Runtime files by length/hash with no unmanifested files. The same
complete Package and installed Runtime inventories passed after activation.

Exact attributable backups of both consumer package files, previous active pointer
and launcher were saved before mutation. Protected administrative file existence/
SHA-256 values remained unchanged. All 7785 pre-existing `Library/ResDB` files
outside the permitted new Runtime subtree and pointer/launcher retained their
path/length/last-write metadata, including old Runtime and queue/index/log evidence.
This checks preserved metadata, not database-content hashes or SQL/resource scans.
The consumer settings, project identity, queues and historical generated state
were not reset. The existing shared toolchain guard forced
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before SDK probes and verified unchanged
persistent User/Machine environment; no persistent environment write occurred.

### Immutable evidence and bindings

All evidence below is under `.codex-artifacts/task098-deploy-20261015a/` unless
an absolute consumer path is stated. Logs are bounded: publish 4479 bytes,
install 82 bytes, ValidateOnly 105 bytes. The before-inventory contains metadata
for 7785 generated files and is 1572436 bytes, not a resource/database dump.

| Artifact / binding | SHA-256 |
| --- | --- |
| `Deploy.ps1` | `ada0a8b0e6285e34508aee8e0cc2480f6e06ac163ed691808c25fbb1ddf9c4c9` |
| `publish-before.json` | `f29cb7c319d83e864d6e570eb8f5771416dd378d88a25240584e1ae20cc3f4a5` |
| `publish-result.json` | `0eb52400439b59b5d5a7e90ae52d2be20a6f6a3679a8ff3c12e6a794a63413ff` |
| `publish.log` | `f29b5f380fd4898ddf2cb9d4fcf6ff194dae122f90dcc7eadbbd799f1181754d` |
| `install-before.json` | `f0b733e9f344715d84e051af9891e623feedc04cb409d315500bba09b811c7b6` |
| `install-admission.json` | `34025d777be9b09384c60ef2568695967d0fe61b505e80e5c718fd3b15aefc96` |
| `install-result.json` | `f30445e018703ff08d002da3980461bb01d5840d971e11e34fde984f2bfd432e` |
| `install.log` | `a1f71044f1205e5a7868cb669c6e01770d490eae85105be2e1716da61ea391e6` |
| `verify-result.json` | `45134d04033daab2df864f0f392d4a7ec1bc45b05a000b655c4c14748d9739f3` |
| `validate-only.log` | `d8214987a8b002d0e637695a799622e442d3bb8433693d7dfae2a732370a0c47` |
| `manifest.before.json` | `b6d0ed53412100f98fb855a2fd9f39616781275083adfe53e460c806fcc7c5eb` |
| `packages-lock.before.json` | `679b3b92313958606d735cfc2f63f760930c165b155e2cba26db6e2ec33a07e3` |
| `active-runtime.before.json` | `b0e91ca91bf4483440d2f65bb7deedb11fb910ead1da6f7ae8e702303b850d09` |
| `launcher.before.ps1` | `d256e9d0b48118754df54fb581d995563c599018c09730b7f28bbb7e8a41f637` |
| New release `release.json` | `0c74a7913fa2452a6df2c8dcbec8fcbc0761338f2bbc22371221545e9f5214fd` |
| New release / installed `runtime-manifest.json` | `e3124bff33d56ac4d1e19b2d8434dc64d3e41039a4ebde2ee67e16f5db2f133e` |
| Consumer `Packages/manifest.json` | `79dfb98005de7f8c97024b44fac1ae4b37f3f664bf2b78e3f9a5ba2d63d27664` |
| Consumer `Packages/packages-lock.json` | `44efd6d9c4823a89012cc3fa3a0a7bcb88321f80ef108a133a0209b495b4882c` |
| Consumer `Library/ResDB/runtime/active-runtime.json` | `65b4239b406b5477b20de7fa5642c15cb91f7c6d84c9d134f88e9cd145d5accd` |

Source remains at the reviewed UI Window/helper/test hashes recorded above;
published inventory binds the current accepted TASK-097 implementation in the
same release. No source checks or TASK-097 tests were rerun in this deployment.

NOT RUN: Unity launch/Editor/Test Runner/MCP/BatchMode, Service initialization or
Retry, indexing/Full Rebuild, real asset/SQL scans, UI visual/interaction or
diagnostic/performance acceptance, process termination, broad cleanup/reset,
remote publication, Git stage/commit/push, AIServer Memory/Wiki. This stage does
not convert the historical 750s diagnostic run into a new run authorization.

Completed: single combined local release, distribution verification, packaged
ZT Runtime install/activation, exact UPM switch, installed binding/preservation.
Next actor: Verifier (independent read-only deployment review).
Next action: review this stable evidence once, then hand off to User to reopen ZT
and confirm consumer compilation/readiness before any live UI/diagnostic action.

## Independent Deployment Review - 2026-10-15

Profile: `resdb.verifier.deep`; read-only deployment evidence review.
Functional verdict: `PASS`; evidence status: `COMPLETE` for local release/install
only. No concrete deployment issue or BLOCKER found.

Release `task098-ui097-20261015a`, current ZT UPM references, Runtime pointer and
manifest binding match. Published inventory contains the reviewed TASK-098 UI.
Byte comparisons against backups confirm each consumer package file changed only
the single ResDB reference. Declared evidence, backups, current configuration
and manifest hashes match. Existing stage results support complete 143-file
Package and 244-file Runtime verification and launcher ValidateOnly success.

The preservation script and results correspond: 14 previous release manifests,
protected administrative hashes and paths/length/last-write metadata of 7785
pre-existing generated files remain unchanged. Generated-file metadata is not a
database-content hash or SQL validation. Existing records support unchanged
persistent environment and no termination of other projects' processes.

NOT RUN by Verifier: build/test/publish/install/ValidateOnly reruns, Unity,
Service, MCP, indexing, resource/database scans or file writes. Actual consumer
Unity compilation, UI interaction and TASK-097 live diagnostics remain DEFERRED.
Parent persisted the returned report; TASK-098 is not closed as live accepted.

Completed: authorized combined local deployment and exact config-delta review PASS.
Next actor: User.
Next action: reopen `F:\work\ZT\Client`, wait for compilation, open Project
Control and report compilation errors/readiness. Do not click indexing, Rebuild
or other control actions before the next live handoff.

## Human reopen and initial UI observation - 2026-10-15

User reports ZT reopened without errors and supplies
`codex-clipboard-04b44c8f-1da6-4c31-9f38-fc1fcbd555c0.png`.
Human consumer compilation/no-error confirmation is received. The new shared
summary and Query tab are visibly loaded. This is initial UI evidence, not
completion of all interaction or TASK-097 diagnostic acceptance.

Parent read-only checks confirm Unity PID 45864 targets `F:\work\ZT\Client`
with Unity 2022.3.47f1. Current UPM reference and active Runtime both select
`task098-ui097-20261015a`; pointer manifest SHA-256 remains
`e3124bff33d56ac4d1e19b2d8434dc64d3e41039a4ebde2ee67e16f5db2f133e`.
No matching ZT Sidecar process was observed. Screenshot readiness is unconfirmed
(`Waiting for first full index`). The stored stopped/cancelled, not-published,
completed status belongs to the prior job
`65feb0a7-f42e-4e1a-94d6-ae33e1e8127d`, updated 2026-10-15T03:11:28Z;
it is not evidence of a new run or a current startup failure. No active baseline
is reported. No control request, Service or index was started by the parent.

Completed: human compile-clean/new-UI observation and installed identity check.
Next actor: User.
Next action: click the visible Retry Service once, then report its result for
read-only readiness confirmation. This starts only the existing bounded
lightweight readiness path; do not click First Full Index/Full Rebuild yet.

## Human Retry Service and readiness confirmation - 2026-10-15

User clicked Retry Service once and supplied
`codex-clipboard-5dec4a1c-f1f3-42d9-b0f4-13d6155734a0.png`. The shared summary
now shows `Service ready (query transport confirmed)`, no queryable baseline,
and first index not started/Idle. Setup technical settings are collapsed. The
transient retry acknowledgement has given way to readiness. These are observed
UI states, not all-scenario interaction acceptance.

Parent read-only checks bind Service PID 36704 to the installed
`task098-ui097-20261015a` executable and exact ZT project. Owner project/instance
match configuration; owner process-start ticks `639276450350823317` equal the
running process. Launch ID `3d443e01-59a6-473d-b506-03dbbc96e778`, active lease
and fresh heartbeat are present. Status matches config hash
`8f83f159db7af5d77242404a4b6ec8e651cb16382b69efecff2febb552985d22`,
has no command, no active generation, worker_phase none, zero counters and no
last_error. Requests/claims contain no files. Processing state stopped is
compatible with the separately confirmed lightweight Service readiness; it is
not a startup error. Parent sent no index/control request or process mutation.

### Proposed combined live observation (not started)

Use the already installed joint release; no new publish/install. Proposed scope
is one human-started First Full Index, 600s performance target and an explicit
750s finite command stop budget, matching the prior diagnostic observation for
comparison. Target miss is observational; stop-budget cancellation is not a
successful complete rebuild. User controls Start and any manual Cancel; existing
deadline enforcement remains in force. Parent/authorized task observes bounded
existing status, memory and TASK-097 phase receipts, then consumes the terminal
result and obtains one read-only evidence review. No retry, new instrumentation,
resource-content scans, SQL, policy changes or process termination.

Acceptance reports UI transitions/admission/progress/terminal state separately
from TASK-097 attribution data and complete-index/performance outcome. This
proposal requires the next User run decision; deployment authorization alone
does not silently repeat the historical 750s run.

Completed: human Retry Service and matching installed Service readiness confirmed.
Next actor: User/Planner.
Next action: confirm the single proposed bounded joint run, then prepare existing
read-only observation before instructing the user to enter the budget and Start.

## Authorized single joint live run and start preparation - 2026-10-15

User accepted the proposed single joint live run with "同意". The grant covers
one human-started First Full Index on the installed TASK-098 UI + TASK-097
Runtime, 600s performance target and explicit 750s command stop budget, bounded
read-only observation through terminal, then the declared independent read-only
terminal review. No second Start, retry, publish/install, threshold/profile
change, control automation or process termination is authorized. Human owns
Start and any manual Cancel; existing Runtime stop enforcement is unchanged.

Parent start preparation at 2026-10-15T15:27-15:28+08:00 confirms the same
release/pointer, project config/identity, Unity PID 45864 and Service PID 36704.
Owner is active with a fresh heartbeat and the already matched launch/start
identity. Status has no command, no Worker, no baseline or last_error, and
request/claim directories are empty. Active profile remains
`development_validation/v2`, configuration
`7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180`, epoch 1.
Scope remains Assets with `**/AIWork/**` excluded and existing large YAML policy.

Read-only memory baseline: Unity working set 4,648,394,752 bytes and private
memory 4,432,240,640 bytes; Service working set 53,886,976 bytes and private
memory 19,996,672 bytes. OS FreePhysicalMemory is 6,649,556 KiB (about 6.34 GiB),
with TotalVisibleMemorySize 33,433,204 KiB. These are pre-run observations, not
run peaks, available commit guarantees or a changed memory admission policy.
No SDK, Unity control command, resource content or database was touched.

Pre-run evidence is saved under `.codex-artifacts/task098-live-20261015a/`.
Actual run identity and durable claim/deadline will be bound after the single
human Start, not inferred from this preparation time, Service uptime or click
time. Existing diagnostics/status/receipts are the observation source; do not
add product instrumentation or unbounded samples. Separate UI observations,
TASK-097 inclusive/nested phase evidence and full-index/performance outcome.

Completed: accepted one-run scope and read-only start preparation.
Next actor: User.
Next action: open Index, enter 750 seconds, click First Full Index exactly once
and report the click. Parent then keeps observing this one run to terminal and
hands stable evidence to the independent Verifier. Do not Retry/Initialize,
change profile or submit another index command.

## Human Start and bound run - 2026-10-15

User reports First Full Index clicked once. The admitted command is
`607ae636-14f8-4e1f-a427-aa9c81e73874`, job
`job-607ae63614f84e1fa427aa9c81e73874`, Worker PID 29384, worker launch
`c0e7f407-869d-42b9-815e-a289ea12182f`, generation
`6435659e-573d-4f27-a1c6-674a332f3316`. Service PID remains 36704.
Initial observation shows matching running command/claim, validating_manifest,
no prior active generation and no last_error. This is start evidence only.

Authoritative fast handoff run_budget binds admission 2026-10-15T07:30:18Z
(15:30:18 +08:00), 750000ms stop budget and deadline Unix ms 1792050168000
(15:42:48 +08:00). The 600s observation target is 15:40:18 +08:00 and does not
cancel work. These are not derived from Service uptime or the reply time.
Launch available physical memory is 6,356,389,888 bytes and the existing policy
sets effective Worker working-set ceiling 1,589,097,472 bytes; no limit changed.
The handoff retains defer_large_yaml true, v2 coverage, accepted profile identity
and Assets scope with AIWork exclusion.

Next actor: Coder (bounded observation), then independent read-only Verifier on
stable terminal evidence. Parent remains active; only human Start/Cancel and
existing Runtime deadline enforcement may control this run. No retries.

## Single Live Observer Result - 2026-10-15

Profile: `resdb.coder.deep`; sole operational observer/evidence writer. This
consumes only the human-started admitted run above. Writer is released and the
observation process has exited; no second run or control action was submitted.

Runtime outcome: **CANCELLED / stop_budget_expired / NOT PUBLISHED**.
The 600s complete-index performance target was missed. This is NOT a successful
Full Rebuild or complete/queryable index acceptance. Evidence consistency is
PASS for the captured result/ack/lifecycle/phase bindings; memory evidence is
explicitly PARTIAL because the existing collector reports unavailable observations.
Independent read-only terminal review is next; live UI terminal wording still
needs human observation and is not established from administrative JSON alone.

### Attempt identity and terminal convergence

The single command/job, generation and Worker launch remain exactly those in
Human Start and bound run. Lifecycle reports one successful launch and maximum
one concurrent Worker; PID/start identities matched throughout the sampled live
period. Admission 07:30:18Z and 750000ms deadline 07:42:48Z are bound by the
unchanged handoff. No deadline is inferred from Service `elapsed_ms` (uptime).

- At admission+603.0s, existing status was still building_candidate with
  44158/133989 records and no active baseline. The 600s observation target did
  not itself submit cancellation.
- Terminal lifecycle and matching acknowledgement record 07:42:48Z, cancelled.
  Worker result: `stop_budget_expired`, `published=false`, 58115/133989 records,
  58115 identities, 904224 facts, database_bytes 0, active generation before/after
  both empty. Worker elapsed is 749633ms; Service monotonic total is 750380.5353ms.
  These measure different local intervals and are not substituted for admission.
- First terminal sample at 07:42:52.6219906Z (admission+754.6s) finds Worker PID
  29384 absent, Service idle, command_completion completed, command_publication
  not_published, first_full_complete false and no last_error. Matching index claim
  is absent; lifecycle is_terminal/claim_retirement_eligible true; durable ack
  agrees. Both existing Worker fast-staging and staging directories are empty.
  This is bounded filesystem/status cleanup evidence, not a database-content scan.
- Existing memory receipt independently records first cancellation source
  `run_budget_expired` in Service domain `service:command:607ae636-14f8-4e1f-a427-aa9c81e73874`
  at 749356ms / worker_wait, and Worker domain
  `worker:c0e7f407-869d-42b9-815e-a289ea12182f` at 749034ms / building_candidate.
  These independent monotonic clocks must not be subtracted or ordered as a
  causal race. No manual Cancel or observer control was submitted.

### Bounded observation and memory limits

Task-local `Observe.ps1` ran once and exited 0 on the first terminal sample. It
saved 17 immutable snapshots, at approximately 30s intervals from 07:34:47Z
(admission+269.4s) through 07:42:52Z; 16 contain a live matching Worker. Each
snapshot was bounded to 20 administrative paths / 64KiB per record / 512KiB total.
Actual samples are about 15KiB, with the terminal sample 63727 bytes; zero saved
record read errors. Files were read with shared read-only access. Late observer
start means these samples alone do not cover the early run or its memory peak.

| Memory evidence | Worker WS | Worker private | Meaning |
| --- | --- | --- | --- |
| Observer 30s samples | peak observed 278450176 bytes | peak observed 238419968 bytes | 16 matching live observations, not a true continuous peak |
| Existing Runtime diagnostic | peak sampled 511610880 bytes | peak sampled 525602816 bytes | 374 samples, 32 recent ring, existing roughly 2s cadence |
| Worker result / OS process counter | peak WS 521662464 bytes | not reported as a peak | Process lifetime peak counter, separate from sampled extrema |

Existing memory evidence schema is `resdb-memory-incident-evidence-v1`, status
`partial`, partial_reason `unavailable_observations`, unavailable_count 2. All
three roles bind to the expected PID/start identities. Its Unity sampled peaks
are WS 4651331584/private 4498157568 bytes; Service peaks WS 70905856/private
32407552 bytes. System available physical minimum is 4564901888 bytes and
remaining commit minimum 12846026752 bytes. These are sampled minima, not proof
that no shorter pressure occurred. Memory summary contains no warning/low/stop
event; recorded cancellation is deadline expiry, not attributed to memory.
Effective Worker WS policy ceiling remains 1589097472 bytes; no policy changed.

### TASK-097 production diagnostic observation

The existing `resdb-candidate-cost-diagnostics-v2` receipt is present and bound to
the exact result/job/launch. It reports `partial=true`, terminal_outcome cancelled,
reason stop_budget_expired. Candidate-build inclusive time is 693578041us.
Ordinary YAML route: 51767 completed, 4064547008 source bytes, 9632080 meta bytes,
371100378us inclusive. Identity-only route: 6348 completed, 3560635us inclusive.
Large/deferred YAML routes have zero counts in this partial traversal; this is
not proof of their absence from the complete project or an exercised route gate.

| TASK-097 fixed phase | Count | Microseconds |
| --- | --- | --- |
| ordinary_yaml_provider_core | 51767 | 339245586 |
| ordinary_yaml_bridge_publication | 153955 | 16479620 |
| ordinary_yaml_bridge_synchronous_wait | 5702 | 12309059 |
| ordinary_yaml_identity_meta_finalization | 51767 | 10555257 |

Provider core excludes its own bridge callbacks but includes reader/diagnostic
work. Bridge publication includes synchronous wait; wait includes caller
resumption and is not queue-only. Finalization includes its publications.
Parallel-attempt totals and nested operations must NOT be summed into wall time.
Existing Aggregator writer 133385058us, commit 21532195us, transaction 2542038us
and queue wait 19471265us remain overlapping diagnostics; publication is partial
and batching/cancellation-terminal/output operations remain unmeasured. These
measurements localize costs on this interrupted traversal; no optimization gain,
complete-index throughput or historical-run causal comparison is claimed.

Worker phase receipt has manifest_baseline 56.0869899s and interrupted
candidate_build 693.5091597s, with validation/publication unentered. Service job
receipt classifies nested Worker timing valid. Worker and Service timings remain
independent; neither nested totals nor their clock ticks are added together.

### Stable evidence, source binding and limits

Evidence root: `.codex-artifacts/task098-live-20261015a/`. The existing preflight
is unchanged. Nine terminal original-byte copies, all 17 samples and task-local
scripts are enumerated with byte lengths and SHA-256 in `evidence-inventory.json`.
`terminal-summary.json` records exact cleanup checks, observed extrema, process
identities, file bindings and copy provenance. Result digest matches lifecycle,
both timing receipts, candidate-cost and memory receipts; ack and handoff digests
match their authoritative bindings. Service status copy is from 15:46 capture
preparation and remains that original captured byte sequence despite heartbeat
updates; sample17 preserves the first terminal status.

| Evidence | SHA-256 |
| --- | --- |
| `evidence-inventory.json` | `6c2ec1227a1cb2aa708431fa337c6e929c17e3e72fb6631959d9b49f98a48fae` |
| `terminal-summary.json` | `aed6e7bd75e2ee3f16d93e77caf73c7a841431de27d207d5998bda4cab86e1b2` |
| `terminal-result.json` | `95f252032b5255af8c6074b9441a8e15bed866e50854fc2eb97533e50f626b12` |
| `terminal-index-ack.json` | `3c12de2862ac0ddb3aade65b5e9a5910b0ba35330c3593dc83706fd1bf75aff9` |
| `terminal-lifecycle.json` | `acc4c7bd2ea0cc75812b30693d26d184a60884b5362cc1885c37e1fcd6cd605d` |
| `terminal-job-timing.json` | `4ce3053d2e32a3ad1445eb7e192209e123d26a4b14ec9e1976939a0eb596bef4` |
| `terminal-worker-timing.json` | `c844f24b6fca9b8a7bb121ee5d3762f0b0e7a1075f0589f7cd13c9501f7005a1` |
| `terminal-candidate-cost.json` | `58997f7c28b126510458c60503339b0ecfb950861e573436c869c5fd426d27a8` |
| `terminal-memory-incident.json` | `bc865ed67c4f020f72439c10ab5d49eb01cc427003318025d6a5d97ad434cf47` |

Release manifest, Runtime manifest/pointer, consumer manifest/lock and reviewed UI
source hashes still match the deployment Result. Installed Sidecar exe hash is
`6d5b7088ad69709013151f10cce725767990efa767a82f2fb4e0a359ae6e02db`;
ProjectService DLL is `865aa1836c59fa5ff79c3e8b4d23381486d19b9b411fd625c90c9665b996003d`.
No source/runtime/UI/configuration mutation, SDK/test, publish/install, automated
Unity/MCP control, resource/Assets/Packages/.meta traversal, SQL or process
termination occurred in observer work. Other processes were untouched.

Evidence-work limitations: an exploratory administrative directory listing was
too broad in output and was truncated; no acceptance relies on that output.
Terminal capture initially stopped on a task-local PowerShell array-expression
precedence error after saving ack/status copies. The task-local capture expression
was corrected, retained those original copies, and captured the remaining evidence
without overwriting them; no product operation was retried. Its console summary
selected an ordered dictionary incorrectly and printed null fields, whereas the
saved JSON was then read back and confirmed to contain the exact values above.

Completed: one authorized run observed through deadline cancellation, terminal
convergence and existing TASK-097/memory receipt capture. Runtime full-index and
600s performance acceptance failed to complete; evidence consistency is separately
ready for independent review, with partial memory and human UI limits retained.
Next actor: Verifier (one read-only terminal evidence review).
Next action: review this frozen result/diagnostic binding and declared limits,
then return Findings to User/Planner. No automatic retry or second run follows.

## Independent terminal evidence review - 2026-10-15

Profile: `resdb.verifier.deep`; one read-only review of stable terminal evidence.
Evidence consistency verdict: `PASS`; evidence status: `WARNING` (memory PARTIAL,
human terminal UI DEFERRED). No contradictory record or new BLOCKER found.
This does not accept Full Rebuild completeness or the 600s performance target.

Result is CANCELLED / stop_budget_expired / NOT PUBLISHED, 58115/133989 records,
no existing or new active generation. Sample-12 at admission+603.043s remains
building_candidate. Handoff admission/budget/deadline match ack/lifecycle terminal
time 07:42:48Z. Result, lifecycle, ack, both timings, candidate-cost and memory
identity/digest references agree. One launch/max one Worker is recorded;
sample-17 shows Worker absent, claim absent and Service idle; summary records
empty staging. Command completion means terminal convergence, not index success.

TASK-097's four fixed phases are measured with the documented nested/inclusive
semantics. No sum-to-wall-time or complete throughput/optimization claim follows.
The existing 374-sample memory receipt has two unavailable observations and stays
partial. First cancellation sources in separate Service/Worker domains are both
run_budget_expired; no memory-triggered cancellation was recorded. Late observer
sampling and process lifetime peaks remain distinct.

All 30 inventory file lengths/hashes, including 17 samples, match. Nine declared
release/install/source bindings match reviewed deployment identity. No full
inventory/protected-state rerun was required. NOT RUN by Verifier: writes,
source re-audit, tests/builds, new runs/control commands, Unity/MCP, SQL/resource
scans or process mutation. Actual terminal UI wording is not proved by JSON.
Parent persisted this returned report.

Completed: single-run terminal/diagnostic evidence review PASS with stated limits.
Next actor: User/Planner.
Next action: user views current Index page and reports cancelled outcome, no
queryable index and retained counters; no Start/Retry/Initialize. Then analyze
this interrupted run's costs without assuming complete-index performance.

## Human terminal UI screenshot - 2026-10-15

User supplies `codex-clipboard-2b718751-3179-496f-91ee-5cda6621e436.png`.
Current Index page confirms Service ready, Cancelled/已取消, no queryable baseline,
phase cancelled, and retained 58115/133989 records explicitly labelled phase-only.
Cancel is disabled with no running/unfinished request/claim as its stated reason.
Configured budget remains 750s while admitted budget is unavailable after claim
retirement; timing is explicitly unavailable rather than fabricated. This agrees
with the independently reviewed terminal state, not a successful rebuilt index.

Nonblocking UI FOLLOW-UP from this screenshot: the bottom historical action
message still says `full_rebuild_v2 request queued` after the authoritative
summary is cancelled. This stale acknowledgement can confuse users, although
the summary, progress and disabled Cancel correctly show terminal state. Record
for User disposition; do not implement an unrequested repair or repeat the run.
This item concerns the generic index submission message, not the previously
closed control-observation/completion finding or observed Retry readiness result.

Observed basic UI path now covers reopen/compile, shared summary, Setup folding,
Query no-baseline explanation, explicit Retry readiness and cancelled Index
terminal presentation. Other scenario evidence remains source/focused-only;
formal release UI TODO remains deferred. Next work is read-only cost analysis
of the captured interrupted run. No new Start or control action is required.

## Frozen next-step alignment - 2026-10-15

User confirmed "ok 同意冻结" after the UI simplification and execution-path
discussion. The UI contract's dated noise-reduction revision now freezes compact
always-visible information, contextual errors/recovery and expanded diagnostics.
It replaces the all-disabled-buttons-with-explanations rule with adjacent reasons
for the current blocked main action, while hiding/folding non-current actions.
It includes state-dependent Retry/Cancel visibility, one budget display, reduced
duplication and replacement of stale submission acknowledgements. Formal release
UI stays deferred. This is design alignment only; no implementation, dispatch,
tests, deploy or new operational run follows from this freeze.

### Frozen performance investigation route

- Use the existing interrupted-run evidence and actual production call path
  first: inventory/Manifest preparation, per-resource route execution, Aggregator
  publication/queue consumption and single database writer. Identify exclusive
  versus nested/overlapping measurements before proposing code changes.
- Confirmed current source structure: `BuildInitialCandidateAsync` starts
  candidate timing before Manifest enumeration/publication, then awaits
  `ExecuteRouteAsync` inside a sequential record loop. Thus 693.5s candidate time
  is broader than parsing/database work, and parser_concurrency=2 in the profile
  does not prove two concurrent route executions on this path. This does not
  establish redundant source reads, exact preparation cost or a twofold speedup.
- Assess whether bounded resource-level concurrency can use the existing profile
  coherently, while retaining a single database writer, bounded memory and queue
  pressure, cancellation, coverage and atomic publication. This is an evaluation
  direction, not an accepted parallel scheduling implementation or changed limit.
- Prefer existing evidence. Do not add timing fields, increase concurrency, relax
  memory protection or repeatedly patch local symptoms before the execution and
  measurement boundaries are understood. If evidence cannot resolve a material
  question, identify that precise gap and propose a bounded next check.
- Keep UI simplification and performance reasoning attributable separately even
  if future authorized work is delivered together. No new task number, source
  repair attempt, large-project run or repository publication is authorized here.

Completed: UI information hierarchy and next performance-investigation direction
frozen in documentation; prior Results/evidence remain unchanged.
Next actor: User/Planner.
Next action: continue bounded read-only execution-flow attribution and agree an
implementation scope before dispatching UI or performance changes.

## Preparation boundary alignment - 2026-10-15

User accepted retaining the current preparation sequence while separating its
costs before selecting an optimization. Development preparation follows the
existing workflow: align the production entry, dependencies, evidence gaps and
acceptance before dispatch. This is not an additional universal review gate.

The v2 runtime preparation responsibilities remain:

- Freeze scope/configuration and establish the durable Unity callback fence.
- Capture one zero-content Inventory; derive the Manifest and candidate from
  that same inventory.
- Classify resources and parse required meta once, retaining the bounded
  projection for downstream routes.
- Sort and check global path/GUID constraints before resource processing.
- Persist and validate the Manifest before consuming its records.

Read-only attribution confirmed that Manifest generation invokes `Open()` on
its newly written output. Generation and reopening both traverse records and
check ordering/uniqueness; reopening also checks payload digests/counts, and
resource processing subsequently streams the records. These passes are observed
structure, not proof that any check is unnecessary or dominates elapsed time.
Ordinary routes reuse parsed meta projections; reopening a meta identity lease
checks stability and is not another meta content parse.

The next proposed measurement boundary separates Manifest collection/meta
parsing/classification, sorting/persistence, and readback validation. Implementing
those observations requires a scoped implementation grant. Existing samples
show 0/0 at admission +299.9s and 1835/133989 at +330.2s; they do not provide
exact Manifest subphase durations or identify a dominant subphase.

Keep the current order for that investigation. Consider consolidation only after
establishing which guarantees can be carried from same-process generation;
retain complete validation for reopening/recovery or other input boundaries.
Bounded concurrency remains a later candidate: the production loop is serial,
and `GlobalCapacityLimits.From` also fixes content-stream capacity at one.
Changing parser concurrency alone would not enable concurrent ordinary routes.
Retain single-writer storage, bounded queue/memory, cancellation, coverage and
failure-atomic publication throughout any separately authorized change.

Completed: preparation responsibilities and measurement-first direction aligned;
this entry records design/source attribution rather than implementation or
performance acceptance.
Next actor: User/Planner.
Next action: define the bounded Manifest preparation-attribution implementation
scope and acceptance before Coder dispatch; UI simplification remains separately
attributable.

## Final disposition - 2026-10-16

User decided to defer the remaining nonblocking stale generic action-message
noise. No further repair, rerun or UI expansion is authorized under TASK-098;
future UI needs must be raised as a new task with its own scope and acceptance.
The implemented development UI and its combined TASK-097 operational evidence
remain historical evidence; formal release UI remains a separate future scope.

Completed: TASK-098 closed with the remaining UI noise accepted as FOLLOW-UP.
Next actor: User/Planner.
Next action: create and align the separate representative Full Rebuild
acceptance task after the TASK-105 source gate.
Gate: no further TASK-098 implementation or validation is pending.
