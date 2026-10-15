# TASK-072: Workspace-local release and consumer installation

## Status

DONE

- Parent task: none (release/install workstream)
- Related task: TASK-067 operational acceptance; TASK-071 source candidate and
  pending lifecycle/UI design disposition remain independent.
- Active actor: User/Planner
- Active writer: none
- Dispatch status: source_distribution_generated_install_pass_done
- User approved the release layout, contract persistence and implementation start
  on 2026-10-08. One serial Coder and independent Verifier chain is authorized.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: release integrity, standalone installation, package inclusion,
  build isolation and activation span publisher/installer/runtime distribution.
- Exact model/reasoning from session-profile-routing-v1; no fallback.

## Objective

Implement accepted Production Project Runtime section 2.1: build and verify once
in the development workspace, then install the same immutable Package/Runtime
release in consumers without building there or using development-checkout files.
Demonstrate this locally with a real production payload and owned generated
consumer filesystem fixtures, preserving the open FixtureProject incident.

## Frozen release layout and entry points

```text
dist/<version>-<release-id>/
  release.json
  package/com.rice.unity-resdb/
    package.json
    Editor/
    README.md
    ... required package/.meta files
    Tools~/RuntimeInstall/ ... standalone installer/launcher support
  runtime/win-x64/
    runtime-manifest.json
    UnityResDB.Sidecar.exe
    ... production DLL/native/license dependencies
```

- Reuse `resdb-mcp/scripts/Publish.ps1` as the supported workspace publisher;
  accept an explicit safe ReleaseId for repeatable evidence. No implicit consumer
  target, installation or activation in the new publish operation. Old combined
  consumer-publish invocation may fail with a clear migration instruction rather
  than retain a legacy parallel behavior. Update directly relevant docs/callers.
- Provide the standalone install entry in the release package's
  `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release>
  -ProjectRoot <consumer> -Activate`. A source-tree wrapper may delegate to the
  same implementation. Installation requires only documented host prerequisites
  and release files, not SDK, source checkout, NuGet or compilation.
- Exact versioned release.json codec is Coder-owned within this contract: bind
  release id, package name/version and complete distributable package file
  paths/lengths/hashes, matching Runtime version/RID and runtime-manifest digest.
  Derive version from package.json and verify actual runtime version agreement;
  reject mismatch, missing/tampered files and unsafe paths before activation.
  No new global registry, latest copy, compressed archive or download service.
- Publish completed directories immutably; use owned work staging outside final
  dist payload, preserve existing completed releases, expose original failure.
- Package is a real installable snapshot preserving .meta identity and necessary
  Editor/asmdef/support files. Exclude build projects, Harness/tests, caches,
  consumer settings and logs. Standalone runtime install support is explicitly
  included. Do not duplicate the whole development Tools~ tree into releases.
- Install validated prebuilt bytes to the explicit consumer's
  Library/ResDB/runtime/releases/<release-id>/win-x64, verify the copy and use
  existing project-local pointer/launcher conventions. Failed install leaves the
  prior active runtime intact; repeated matching install is safe, conflicts refuse.
  Retain old releases; any future cleanup is a separate declared operation.
- Local UPM installation is documented using the published package path. Do not
  silently rewrite a real consumer manifest, project identity, queue, index or
  user settings. Runtime install does not Initialize, launch Service or index.

## Scope

- Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts publisher, restore,
  toolchain, distribution verification, standalone installer/launcher support
  and directly necessary release-focused tests/helpers.
- Package README and release-specific documentation; exact release manifest and
  entry-point details may be added to production-project-runtime-v1 section2.1.
- Minimal build-property wiring only when necessary for isolation/production
  graph. No changes to index/query/identity/recovery product behavior.
- Task append-only results, task-owned ignored evidence, owned validation roots
  and dist releases produced by this task. Planner owns roadmap/task routing.

## Constraints

- Preserve all pre-existing dirty/source/local work. Source snapshot must disclose
  that this release packages the current development candidate, including pending
  TASK-071 follow-up; distribution PASS is not product/live acceptance.
- No reads/mutations of real FixtureProject or external consumer Library, assets,
  package settings, MCP config, queues, acks, claims, runtimes or processes. Reuse
  repository source/evidence only. No Unity/MCP, Editor refresh, Unity launch or
  creation via Unity, Runtime activation in real projects, Full Rebuild or reset.
- Disposable consumer directory skeletons are filesystem fixtures inside the
  task-owned workspace artifact root, not new launched Unity projects. They may
  receive package references and runtime copies solely to test installer behavior.
- Build/toolchain/cache/temp output stays under a clearly owned workspace artifact
  root outside dist and outside real project Library. Reuse pinned SDK/locked
  dependencies; no shared cache deletion, system Temp output or lock regeneration.
- Preserve production/Harness dependency boundary. Publisher builds the actual
  production graph. Installer must not load developer-only toolchain helpers.
- No Git add/commit/push/tag, remote publication/download design, registry or
  Git URL acceptance. No AIServer queries, broad tests or performance claims.
- Old release-format compatibility is not required in development. Explain
  unsupported input explicitly; this does not authorize deleting existing data.

## Acceptance Criteria

- [ ] One real production publish yields the agreed immutable dist layout with
  matching package/runtime release identity and complete validated inventories.
- [ ] Publish requires no target project and leaves real consumer state untouched;
  build/temp output and development/test payload do not leak into the release.
- [ ] Copied standalone release installation runs from release files only, with
  SDK/developer commands unavailable to that invocation, without restore/build.
  Generated consumer gets the correct unchanged payload and validated pointer.
- [ ] Tamper/version mismatch/missing file/unsafe path/conflicting target cases
  refuse before activation, preserving previous active bytes. Use a few meaningful
  deterministic cases, not exhaustive format permutations.
- [ ] Matching install is repeatable; replacing a generated older selection with
  a second valid release fixture preserves prior artifacts and selects only after
  verification. Additional build is not required solely for update testing.
- [ ] Packaged launcher ValidateOnly succeeds for generated installed payload;
  existing side-by-side preservation/failure cleanup expectations remain covered.
- [ ] Evidence contains source/lock identity, exact commands/exits, case counts,
  manifests, cleanup and deferred real Unity UPM/consumer acceptance explicitly.

## Verification

- Implement one focused script entry in resdb-mcp/scripts:
  `./Test-LocalRelease.ps1 -RunId <unique-owned-task072-run> -HardTimeoutSeconds 600`.
- It invokes the real new publisher once, installs through the packaged entry
  into task-owned filesystem consumers, validates inventory/no-build/activation
  and the listed negative/idempotent/update cases, and writes bounded evidence.
  No fake executable substitutes for the successful real payload install case.
- Integrate only directly affected side-by-side preservation/cleanup cases from
  Test-RuntimeSideBySide; no unrelated suite or second full validation pipeline.
- Parse modified PowerShell and inspect materialized command/signature boundaries
  before execution. A source edit phase is not subject to a ten-minute coding cap.
- Each test invocation includes preparation and reporting within600s, reserve60s;
  bounded stdout/stderr and original error, cleanup outcome and immutable receipt.
  Clean only exact task-owned temporary consumer/staging paths after validating
  ownership/containment/no reparse; keep final release and concise evidence.
- Up to three invocations for a coherent development closure. Routine in-scope
  script/compile/fixture corrections can proceed without human reauthorization,
  preserving failed evidence. Ownership/data-loss/activation-integrity failures,
  repeated same-invariant failures or design conflicts stop for Planner review.
  No unlimited retries or expansion; report elapsed budget failures as PARTIAL.
- Stable complete PASS and writer release triggers independent read-only Verifier
  automatically. Review frozen behavior/evidence and adjacent risk, no test rerun;
  target300s/hard600s. Findings returned once to User/Planner for disposition.

## Gate Classification

- Functional hard gates: invalid release identity, bad install, consumer mutation
  by publisher, activation before verification, required developer dependency or
  focused correctness failures.
- Evidence limits: filesystem installation is not Unity UPM compilation/import
  or live Runtime acceptance. Untested OS/remote distribution remains deferred.
- Functional verdict: PASS | FAIL | BLOCKED | INCONCLUSIVE.
- Evidence status: COMPLETE | WARNING | PARTIAL | DEFERRED.

## Operational continuation

After independent source/distribution review, present the exact local release,
package dependency switch and Runtime install actions for FixtureProject. User
controls normal close/reopen. Preserve TASK-067 pending published claim and state;
its recovery/UI design remains its own gate. Actual UPM import, Service readiness,
recovery/query acceptance and any index operation require that named next stage.

## Result

Planner disposition (2026-10-08): attempts 1 and 2 stopped on the same bounded
PowerShell path-literal wiring error (`TrimEnd` received a two-character string),
before final release publication or consumer activation. The Planner classified
this as a local script literal issue rather than a product ownership/activation
design contradiction, preserved both failure receipts, and authorized the third
and final focused invocation only after an AST/static audit of all newly touched
path normalization call boundaries. No fourth invocation is authorized.

Coder result (2026-10-08):

- Functional verdict: `PASS`.
- Evidence status: `COMPLETE` for source, workspace-local production publish and
  generated-filesystem installation; Unity UPM import/compile, real-consumer
  Runtime activation, Service/readiness/index/query and other OS/distribution
  targets remain `DEFERRED`.
- Stable release:
  `dist/0.3.0-preview.1-task072-coder-20261008c`; release id
  `task072-coder-20261008c`; `release.json` SHA-256
  `12cf4cda4d2e2014fce5183f76ce17c62777151e56811c54bed6231d7b52ed0a`.
  Package and Runtime versions are both `0.3.0-preview.1`, RID is `win-x64`,
  Package inventory has 137 files and Runtime inventory has 244 files. The
  bound and actual Runtime-manifest SHA-256 both equal
  `585aeb4673ad4ce858429fa14406a53bf46720e7ead96ac7ad838b267ab771d1`.
- Focused final command:
  `Test-LocalRelease.ps1 -RunId coder-20261008c -HardTimeoutSeconds 600`;
  exit `0`, elapsed `133828 ms`, publisher invocation count `1`, result `9/9`.
  Cases: real production publish; SDK-unavailable standalone packaged install
  plus packaged launcher `ValidateOnly`; matching reinstall; tampered Runtime;
  missing Package file; Package/Runtime version mismatch; unsafe inventory path;
  conflicting target with prior-pointer preservation; and valid side-by-side
  update with prior release retention. Generated consumer fixtures were removed.
- Immutable evidence:
  `.codex-artifacts/task072/coder-20261008c/evidence/receipt.json`. Source/lock
  identity recorded there includes package.json
  `940deb697dff5d87deb643f0b5eeb94b563a71d4796b7b0a10b3063056edbc58`,
  pinned SDK file
  `ff4f3596a75ff63c7bc24ce0e33cc4fbd0bfe67116f5b3dceed30600255775e4`,
  package versions
  `2c893dcaf6fdc73845efe434c2770dba3a3c536ba04ff4aa796a6f607ce333e1`
  and Sidecar lock
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Attempt history is preserved. Attempt 1
  (`coder-20261008a`, exit `1`) failed before build on the generated-root
  `TrimEnd` literal and is recorded at
  `.codex-artifacts/task072/coder-20261008a/evidence/attempt-1-failure.json`.
  Attempt 2 (`coder-20261008b`, exit `1`, `84027 ms`) completed restore and the
  production build in owned staging, then hit the same literal class at
  distribution verification; its receipt is
  `.codex-artifacts/task072/coder-20261008b/evidence/receipt.json`. Both attempts
  removed exact temporary fixtures/staging and created no completed dist release.
  The Planner disposition above authorized the third and final invocation after
  every touched `TrimEnd`/`Replace`/`Split` literal was AST-audited as one
  character. All seven modified/materialized PowerShell boundaries parsed before
  execution.
- Changed source paths: package README; `Toolchain.Common.ps1`, `Restore.ps1`,
  `Verify-Distribution.ps1`, `Publish.ps1`, `Install-ClientRuntime.ps1`, and new
  `Test-LocalRelease.ps1`; Production Project Runtime section 2.1; this task
  result. The final package materializes standalone installer/launcher files at
  `Tools~/RuntimeInstall` and excludes Tests, source build projects, Harness,
  caches, logs and the development `Tools~/resdb-mcp` tree.
- Preserved boundaries: the required startup `git status --short` disclosed only
  pre-existing FixtureProject path states; no FixtureProject file contents,
  generated state, runtime, claim, evidence or assets were read or mutated, and
  no real consumer was inspected. No Unity/MCP/refresh/deploy/Full Rebuild/process
  kill, product index/recovery edit, Git publication or AIServer operation was
  performed. The release snapshots the
  current development candidate, including independent pending TASK-071 work;
  this distribution PASS does not approve that product state.

Writer released. Read-only Verifier returns report for Planner persistence. No
release approval or historical TASK-071 result change is implied by this
distribution acceptance.

## Next

- Actor: User/Planner.
- Action: align the separate real-consumer local UPM/Runtime installation stage
  after the pending TASK-071 product-state decision.
- Gate: source/distribution/generated-install acceptance complete; real consumer
  and Unity/live-product acceptance deferred.

## Independent Verifier Result - 2026-10-08

- Functional verdict FAIL; evidence WARNING. One P1, explicitly non-BLOCKER;
  normal documented release/packaged installation paths passed the bounded
  source/artifact review. Coder's 9/9 remains immutable but does not close the
  directly affected validation caller migration requirement.
- Finding: `Test-RuntimeSideBySide.ps1:237` still calls publisher with
  `-ProjectRoot`, which the new publisher rejects; lines239/264 still call
  installer with removed `-RuntimeRoot` rather than mandatory `-ReleaseRoot`.
  The old successful-activation and publish-failure-cleanup paths no longer
  exercise the supported implementation, while the entry still declares total9.
  This is a deterministic CLI contract regression, not hypothetical hardening.
- Non-BLOCKER rationale: the documented packaged installer works; no data
  corruption, wrong process handling or missing critical release artifact proof
  was found. User/Planner decides repair, explicit retirement/replacement, or
  accepted development-validation regression.
- Verified release.json/runtime-manifest hashes match receipt; package inventory
  137 and runtime inventory244 agree (Runtime manifest separately bound).
  Standalone installer/launcher are included; development Tools tree, tests,
  Harness, build projects and caches excluded. Full payload/version validation
  precedes copy/selection; active pointer is written atomically last.
- Final9/9 receipt, original first/second failures and cleanup are preserved;
  reported source/SDK/package-lock digests match. No rerun, build, install,
  Unity/MCP, real Fixture/consumer/process access or writes by Verifier. Review
  approximately six minutes, within hard600s.
- Actual Unity UPM import/compile, real consumer activation, Service/index/query
  and independent TASK-071 product disposition remain DEFERRED. Existing local
  release is retained as a development artifact, not an approved live deployment.
- Both actors stopped, writer=none. Planner recommends retiring the old validation
  CLI and explicitly mapping its required side-by-side/failure-cleanup coverage
  into Test-LocalRelease, rather than retaining obsolete publisher compatibility.
  This recommendation is not implementation authorization or a User risk decision.
- Next actor: User/Planner. Decide the finding disposition; any repair recheck
  covers this finding and immediate regression only, without a new broad audit.

## User Authorized Legacy Validation Entry Retirement - 2026-10-08

- User chose explicit retirement of Test-RuntimeSideBySide, not restoration of
  obsolete CLI compatibility. Original Verifier FAIL and 9/9 evidence remain
  immutable. Resume the original sole Coder, then the same independent Verifier
  for finding-only recheck after stable focused PASS.
- Replace the old executable test body with a minimal immediately failing
  retirement notice naming Test-LocalRelease as replacement. Accept the old
  Diagnostic switch only to give the same retirement notice; do not forward
  legacy behavior, create output, spawn children or emit historical PASS totals.
  Update active callers/docs as needed, preserving historical task records.
- Map old cases to the new entry's actual coverage. Preserve the relevant
  side-by-side selection/prior-pointer and release preservation, launcher and
  publication-failure cleanup requirements through the supported implementation.
  Retired legacy diagnostics or unrelated old-release garbage-collection scenarios
  are identified explicitly, not silently claimed as newly tested or reintroduced
  as compatibility work. Do not expand product cleanup/deletion scope.
- Add only missing directly required coverage to Test-LocalRelease. Provide a
  bounded focused retirement recheck there using an explicitly named existing
  release, e.g. -RetirementOnly -ExistingReleaseRoot <accepted-local-release>.
  Reuse the existing successful real publish evidence/payload without rebuilding
  when production scripts/package inputs are unchanged. Material changed payload
  or publisher behavior would require reporting that dependency before new publish.
- One focused recheck invocation with the existing600s budget is authorized,
  plus static parse/reference checks. It verifies retirement notice/default and
  Diagnostic exits with no side effects and the directly required mapped behavior.
  Retain original errors/evidence; runtime/Fixture/live/index/Git exclusions hold.
- Stable complete PASS admits finding-only independent read-only review without
  another approval. A new behavior failure or scope/design conflict returns to
  Planner. Writer is released before Verifier; no full repeat audit.

## Legacy Validation Entry Retirement Coder Result - 2026-10-08

- Functional verdict: `PASS`.
- Evidence status: `COMPLETE` for the authorized finding repair and focused
  generated-filesystem recheck. The original Verifier `FAIL/WARNING`, original
  9/9 release evidence and attempts 1/2 remain immutable.
- `Test-RuntimeSideBySide.ps1` now accepts only its historical optional
  `-Diagnostic` switch and immediately writes the same retirement notice to
  stderr and exits `64` for default or Diagnostic use. It names
  `Test-LocalRelease.ps1` and the bounded replacement mode; it creates no output,
  invokes no child command and emits no historical PASS total.
- `Test-LocalRelease.ps1` adds bounded `-RetirementOnly
  -ExistingReleaseRoot <release>` mode. It requires an explicit existing release,
  performs no publish/restore/build, checks packaged installer/launcher source
  binding and signatures, then exercises the supported packaged implementation
  against owned generated consumers.
- Exact focused command:
  `Test-LocalRelease.ps1 -RunId coder-retirement-20261008
  -HardTimeoutSeconds 600 -RetirementOnly -ExistingReleaseRoot
  .\dist\0.3.0-preview.1-task072-coder-20261008c`; exit `0`, elapsed
  `29266 ms`, result `8/8`, publisher invocation count `0`. Evidence:
  `.codex-artifacts/task072/coder-retirement-20261008/evidence/receipt.json`.
  Exact generated fixtures were removed.
- Reused accepted release id `task072-coder-20261008c`; `release.json` SHA-256
  stayed `12cf4cda4d2e2014fce5183f76ce17c62777151e56811c54bed6231d7b52ed0a`
  before/after. No production package script or payload input changed and no new
  release was produced.
- Mapped PASS cases: existing-release no-publish binding; default retirement;
  Diagnostic retirement; packaged install/selection plus launcher `ValidateOnly`;
  matching reinstall preserving pointer bytes; conflicting update preserving the
  prior pointer/release; valid side-by-side update retaining the prior release;
  and immutable attempts 1/2 failure receipts with no failed final release or
  retained publisher staging. The new publisher has no consumer target, so the
  old publisher-to-consumer pointer assertion is intentionally replaced by
  release immutability and installer prior-pointer checks.
- Explicitly retired, not claimed covered: old incompatible-host diagnostic
  probes; inactive/process/unknown release garbage collection; malformed-pointer
  garbage collection; reparse-candidate garbage collection; and the obsolete
  synthetic cleanup-failure hook. The first host case retains supported-entry
  guards but was not rerun; the garbage-collection/diagnostic cases are outside
  this finding repair and were not reintroduced.
- Static gates passed before the sole invocation: both modified scripts parsed;
  retirement entry parameter signature retained `-Diagnostic`; replacement mode
  exposed `-RetirementOnly/-ExistingReleaseRoot`; retirement AST contained only
  built-in `Set-StrictMode` and zero external/child command boundaries; active
  obsolete `Publish -ProjectRoot` / installer `-RuntimeRoot` references were zero.
  Final source hashes: retired entry
  `dbe7f50950de8719ca20232f4a74075ecdfe6270b16af8431e95f6fb754c3493`;
  focused entry
  `c813d02c92ba9075d8495aab1ec6acc6be5e8e0a40b1ec3eb8bd7cfa8d70e708`.
- Preserved boundaries: no FixtureProject/live consumer, Unity/MCP, Runtime
  process, index, Git publication or production payload operation. Only task-owned
  generated consumer fixtures and the existing accepted release were read; the
  release was unchanged.

Repair writer released. Next actor is the same `resdb.verifier.deep` for the
original finding and immediate regression only, without rerunning tests or
expanding into a full audit.

## Independent Finding-only Recheck and Planner Closure - 2026-10-08

- Same independent Verifier returned functional PASS / evidence COMPLETE for
  the authorized retirement finding and immediate regression. Original P1
  non-BLOCKER finding CLOSED; no new findings. Prior FAIL remains immutable.
- Verified default/Diagnostic retirement notice and exit64, absence of child
  execution and historical PASS output, supported replacement installation and
  explicit mapping of retained versus retired/uncovered validation scenarios.
- Focused8/8 receipt is internally consistent: exit0, 29,266ms, no publisher
  invocation, fixtures removed. Release digest unchanged; packaged installer and
  launcher source bindings still match. No active obsolete CLI references remain
  in the two scoped scripts. Verifier performed no rerun/build/publish/live access
  or source/task/evidence/Git writes.
- Planner accepts the original review's verified scope plus finding closure and
  marks TASK-072 DONE for source, workspace-local distribution and generated
  installation. Old validation entry is explicitly retired as User chose.
- Preserved release: `dist/0.3.0-preview.1-task072-coder-20261008c`.
  No production payload changed during finding repair. Both actors stopped and
  writer released. No commit/push or real consumer operation occurred.
- Deferred: Unity UPM import/compile, real Runtime activation and Service/index/
  query acceptance. TASK-071 pending product semantics are not accepted by this
  release-tooling closure. Next actor User/Planner: align the next operational
  stage only after its explicit scope and product-state prerequisites are settled.
