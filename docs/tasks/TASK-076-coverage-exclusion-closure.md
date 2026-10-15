# TASK-076: Coverage exclusion semantics closure

## Status

DONE

- Parent task: `TASK-075-representative-rebuild-v2`
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `done_v2_exclusion_fixture_settings_scope`
- User accepted product rule on2026-10-09: exclude AIWork directories at any
  depth inside configured roots. This freezes semantics,not source execution.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: authoritative settings,formal binding,inventory and Unity
  callback scope must agree across real production and Harness graphs.
- Exact models/reasoning from session-profile-routing-v1.md. One execution grant
  covers Coder and admitted independent Verifier. Sole writer; parent waits.

## Objective

Close the proven contradiction where settings/formal settings readers reject
`**/AIWork/**`,while existing Service/queue scope supports glob rules. Authoritative
configuration must carry the agreed exclusion unchanged through initialization,
binding/hash,inventory/source routes and callback maintenance. Do not merely
disable validation or permit a rule that later matches a different resource set.

## Frozen semantics

- AIWork exclusion is explicit configured `**/AIWork/**`,not a hardcoded global
  directory ban. It applies at any depth beneath configured roots,including
  Assets/AIWork and Assets/Feature/AIWork; excludes the directory subtree from
  index identities/Facts/edges and source/.meta content routes where scope is
  evaluated. Existing containing directories and ordinary siblings remain in scope.
- Match complete normalized path segments using the established Unity/production
  path comparer. Do not exclude substring names such as AIWorker or MyAIWork,or
  ordinary files merely containing AIWork in their name. Root/scope limits still
  apply; pattern does not authorize scanning outside configured roots.
- Keep bounded concrete path-prefix exclusions and the established required
  recursive folder form `**/<directory-name>/**`. Reuse existing matching/normalization
  primitives where feasible; no special whitelist for AIWork,no unbounded regex
  framework or new general-purpose glob feature project. Do not reinterpret other
  previously supported runtime rules silently; disclose any incompatible grammar
  needed before implementation rather than inventing acceptance for it.
- Canonical settings and binding retain the same rule bytes/order; settings hash,
  config hash and queue scope bind the effective rules. Same valid adoption is
  idempotent; a changed exclusion is a scope change,not a new logical project ID.
- Initialize creates formal binding/capture and requests lightweight readiness,
  never a resource scan/index request. Preserves explicit development-reset policy;
  no migration aliases,parallel queues or compatibility with obsolete data required.
- Imported/deleted/meta-affected/moved callback paths use the same scope semantics.
  Excluded-only changes do not index/read that subtree; cross-boundary moves retain
  required in-scope removal/addition without losing their accepted path ownership.
  No synthetic assertion may substitute for production settings/route integration.
- Invalid absolute/traversal/backslash/control/unbounded paths remain rejected;
  roots remain concrete and bounded. Path validation and exclusion-rule validation
  have distinct responsibilities rather than weakening all resource path checks.

## Scope

- Existing Editor settings and shared/formal binding settings/protocol validation,
  query/producer scope checks and callback ingress/queue matching directly affected.
- Existing ProductionExcludeMatcher,production inventory/path scanner and incremental
  scope consumers only as needed for one consistent rule; no unrelated routes/parser
  rewrite. Reuse a production shared exclusion helper if that removes proven semantic
  duplication; dependency direction stays production <- tests.
- Direct contract updates for coverage paths/formal binding/v2 scope,selected
  contract fixtures and exact focused selector registration/wrapper.
- Coder reports exact touched files and all participating exclusion consumers.
  Do not scan whole repository or historical evidence to discover unrelated issues.

## Verification

- Generated evidence only. Add one focused selector `focused-coverage-exclusion`
  through the existing Run-Contract-Tests.ps1 wrapper. This grant,when issued,
  covers one invocation `-Selector focused-coverage-exclusion -RunId <unique-id>
  -HardTimeoutSeconds 600`; inclusive automated budget600s,first failure stops.
- Primary fixtures cover production settings admission (not only Harness substitute),
  canonical settings/formal binding/hash equality,idempotent initialization,
  root/deep AIWork exclusion,substring/normal-file counterexamples,inventory/body-read
  exclusion,callback imports/deletes and moves crossing scope,and malformed rules.
  Use deterministic generated owned files/trees; no real Unity project required.
- Sole bounded nearest regression set: existing ProjectBindingAdmission focused
  fixtures and FullRebuildImportQueueV2 focused fixtures,called by this selector.
  Report primary/adjacent names and exact counts; no all-suite regression.
- Wrapper validates actual Harness and production dependency graphs with independent
  0-warning/error/provenance checks,protected locks and cleanup. Harness-only fixture
  APIs and Program dispatch remain guarded; no production references to test code.
- Record source snapshot,10-lock identities,command/exit,original error,elapsed,
  owned cleanup and stable handoff. Preserve TASK-075 operation error immutable.
- Independent Verifier reviews frozen requirements/original mismatch and immediate
  regressions only,target300/hard600,no build/test rerun or expanded audit.

## Constraints and non-goals

- Do not touch either real project's Assets/.meta,settings,UPM config,Library queues,
  installed Runtime or evidence. ZT is currently open but outside source task scope.
- No Unity/MCP/CLI action,resource scan/private Dataset,Initialize/reset/retry,
  Service/Worker process control,Full Rebuild,performance test,Runtime publish/install,
  restore outside named validation wrapper,full regression,stage/commit/push.
- No AIServer Memory/Wiki. Preserve dirty/untracked user state and old failures.
- Do not replace all-level exclusion with only Assets/AIWork,enumerate directories
  to expand a pattern into a fixed list,or change test scope to obtain PASS.
- Findings returned once; user decides repair/deferral. Source PASS requires a new
  accepted immutable release and separate target installation before TASK-075 retry;
  never edit R6 dist/installed package in place or call source-linked ZT fixed.

## Acceptance criteria

- [x] Same required exclusion is admitted and preserved by real settings,formal
  binding,Service/queue/source-route consumers with the frozen canonical hashes.
- [x] Root/deep directory exclusion and negative/cross-boundary fixtures pass without
  excluded resource-body reads or stale in-scope contributions.
- [x] Invalid paths/rules fail closed; ordinary path validation and initialization
  non-indexing/same-project identity boundaries remain intact.
- [x] Single focused primary/nearest regression run passes real dual graphs and
  cleanup with stable source/locks; independent frozen review accepts the scope.
- Functional verdict PASS/FAIL/BLOCKED/INCONCLUSIVE; evidence COMPLETE/PARTIAL/WARNING.
  Generated PASS is not Unity/representative/index/performance/release acceptance.

## Result and next

Coder returns immutable stable result with changed files,matched consumers,
commands/counts/identity,original errors,cleanup,limits and next_handoff. Verifier
read-only returns consolidated findings/verdict; parent persists without duplicate audit.

- Actor: `User/Planner`
- Action: align TASK-075 same-release ZT installation/adoption continuation.
- Gate: TASK-076 DONE for v2 exclusion/Fixture settings only. ZT installation,
  adoption and Full Rebuild require their named authorization; no Git publication.
- Dispatch status: `done_v2_exclusion_fixture_settings_scope`.

## Attempt 1 Authorization - 2026-10-09

User authorized the frozen source/generated task and automatic serial Coder to
independent Verifier chain. Profiles use `gpt-5.6-sol` / `max` as registered.
This does not authorize real-project actions, Runtime publication/installation,
Full Rebuild, new attempts, or Git publication. Earlier TASK-075 failure remains
immutable. Coder is the sole writer; parent waits for the stable handoff.

## Attempt 1 Coder Result - 2026-10-09

Immutable result: `PARTIAL / STOPPED_ON_FIRST_VALIDATION_FAILURE`.

- Functional verdict: `FAIL`.
- Evidence status: `PARTIAL`.
- Executed source identity: Git `HEAD`
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty, generated
  validation source snapshot
  `53cfcb41743b31c472fdaf9b81857aa71df6098081e6d1a018c72d420d8f914b`.
- Implemented before the validation stop: one shared bounded exclusion grammar
  and segment matcher; authoritative settings/formal binding/configuration
  validation and hashing; Editor callback queue filtering; Service/Worker
  matcher reuse; Source Epoch binding retention; excluded-directory Inventory
  pruning; guarded TASK-076 fixtures/selector; and direct contract updates.
- Touched implementation/validation files:
  `Editor/Core/UnityResDBProjectBindingIdentity.cs`,
  `Editor/Core/UnityResDBSettings.cs`,
  `Editor/Control/UnityResDBExternalControlProtocol.cs`,
  `Editor/Watch/UnityResDBImportQueueV2.cs`,
  `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`,
  `ProductionProjectService.cs`, `SourceEpochKernel.cs`,
  `SourceEpochWorkerGate.cs`, `SourceEpochProductionWorkerSession.cs`,
  `CoverageExclusionContractTests.cs`, `Program.cs`, and
  `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`.
- Touched contracts/result file:
  `docs/contracts/external-source-reference-index-v1.md`,
  `docs/contracts/project-binding-and-admission-v2.md`,
  `docs/contracts/full-rebuild-import-queue-v2.md`, and this task card.
- Participating consumers identified: `UnityResDBSettings`,
  `UnityResDBProjectBindingSettings`, Editor and Service external project
  configuration readers, `UnityResDBFormalImportCapture`, Editor and production
  v2 import queues, `ProductionExcludeMatcher`, production manifest scanners,
  Source Epoch frozen binding/Inventory/Watcher/Worker routes, representative
  manifest/composer routes, and incremental observation processing.
- Static precheck before the one run: wrapper PowerShell parser errors `0`;
  selector registrations `3`; TASK-076 Harness guard start/end `1/1`; old
  duplicate queue/production matcher definitions `0`; scoped diff check exit `0`.
- Sole authorized command:
  `Run-Contract-Tests.ps1 -Selector focused-coverage-exclusion -RunId task076-attempt1-20261009T120000Z -HardTimeoutSeconds 600`.
  Process exit `1`; wrapper receipt elapsed `21,795 ms` (caller wall about
  `25.03 s`), below the inclusive `600 s` budget.
- First/original failure: Harness graph compilation reported `0` warnings and
  `2` errors. `CoverageExclusionContractTests.cs:322` and `:326` call
  `ContractFixtureResult(string, bool, long, string?)` without the required
  `ElapsedMilliseconds` argument (`CS7036`). Wrapper surfaced
  `dotnet failed with exit code 1.` No correction or retry was made.
- Fixture execution counts: TASK-076 primary `0/5` run; ProjectBindingAdmission
  adjacent `0/22` run; FullRebuildImportQueueV2 adjacent `0/6` run. Harness graph
  did not complete; production graph did not start. No PASS is claimed.
- Protected locks: all 10 identities remained at the wrapper-observed values:
  Project Service production `c9a02435...72b`, Project Service validation
  `5b9ab057...5c11`, provider win-x64 `4c435eb1...2338`, Aggregator production
  `b51840fa...baad`, Aggregator validation `3a887488...5317`, Provider Harness
  `bb4d1e45...1792`, Provider production `5dcf4766...c38b`, Stable Reader Harness
  `9221d289...801`, Stable Reader production `80b6f891...0f27`, and Sidecar
  production `28bc999b...bdad`.
- Generated evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task076-attempt1-20261009T120000Z/result.json`,
  SHA-256 `c96ccb31d16d49fb0b816ff837143569df891f73a346ebbeac63144c7755e48d`.
  Receipt status `failure`, command identity
  `project-service-focused-coverage-exclusion`, cleanup `removed`, cleanup error
  `none`; the owned run root is absent after cleanup.
- Limits/exclusions honored: no Unity/MCP, real/private resource, target project,
  Runtime, reset, publish/install, Full Rebuild, Git staging/commit/push, AIServer,
  process-control, second wrapper invocation or validation retry. TASK-075's
  operation failure and R6 release remain unchanged.
- Stable handoff: source edits stopped at the failed snapshot. The compile defect
  is narrow and attributable, but fixing it requires a newly authorized attempt;
  independent Verifier admission was not reached.

Completed: Attempt 1 implementation reached its first validation failure and was
stopped with immutable generated failure evidence.
Next actor: User/Planner.
Next action: Decide whether to authorize one bounded repair attempt for the two
missing `ContractFixtureResult` elapsed arguments and the same focused wrapper.

## Attempt 1 Planner Disposition - 2026-10-09

Received the stable Coder FAIL/PARTIAL result and matching failure receipt. Preserve
Attempt 1 unchanged. No Verifier dispatched: Harness compilation failed before
any primary/adjacent fixtures or production build ran. This fixture compile gap
does not establish an exclusion product failure or a product BLOCKER. Source
acceptance remains pending. Coder stopped; active writer released.

Proposed Attempt 2 is limited to the two missing fixture elapsed constructor
arguments and one invocation of the same named wrapper under its 600s budget.
No semantic/production repair, retry, deployment or real-project action is
authorized by this proposal. If the newly authorized run fully passes, the
already declared independent Verifier follows automatically.

## Attempt 2 Authorization - 2026-10-09

User explicitly authorized the proposed narrow repair: only supply the two
missing `ElapsedMilliseconds` constructor arguments in
`CoverageExclusionContractTests.cs`; preserve assertions and all production
semantics. One new unique run of the same `focused-coverage-exclusion` wrapper,
hard/inclusive automated budget600s, first failure stops. Full dual-graph and
primary/declared adjacent PASS admits the automatic independent read-only
Verifier. Attempt 1 is immutable. No real-project, Runtime, Unity/MCP, deployment,
new attempt, stage/commit/push or other expanded action is authorized.

## Attempt 2 Coder Result - 2026-10-09

- Role/result: `resdb.coder.deep`; functional verdict `FAIL`; evidence status
  `PARTIAL`; stopped on the first validation failure. Attempt 2 authorization is
  consumed, and no independent Verifier was admitted.
- Authorized repair completed: `CoverageExclusionContractTests.RunOne` now uses
  a real `Stopwatch` measurement and supplies elapsed microseconds to both
  `ContractFixtureResult` paths. Assertions and production semantics were not
  changed.
- Executed source identity: Git `HEAD`
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty, generated
  validation source snapshot
  `5de21979ed6dabc82f54b3ca12b2019245cc3934a39238db7f04bc08c939e836`.
- Sole authorized command:
  `Run-Contract-Tests.ps1 -Selector focused-coverage-exclusion -RunId task076-attempt2-20261009T040639Z -HardTimeoutSeconds 600`.
  Process exit `1`; wrapper receipt elapsed `45,266 ms`, below the inclusive
  `600 s` budget. No retry or second wrapper invocation occurred.
- Build graphs: Harness graph passed with `0` warnings and `0` errors and all 5
  declared Harness outputs validated; Production graph passed with `0` warnings
  and `0` errors and all 5 declared Production outputs validated.
- Fixture execution counts: TASK-076 primary `4/5` passed before the first
  failure; ProjectBindingAdmission adjacent `0/22` run; FullRebuildImportQueueV2
  adjacent `0/6` run. The adjacent groups were not reached, so no complete PASS
  is claimed.
- First/original failure:
  `production_inventory_and_body_routes_skip_excluded_subtrees` returned
  `ProjectServiceContractException: Manifest resource paths must be bounded Assets or Packages paths without .meta.`
  No repair or retry was made after this failure.
- Protected locks: all 10 identities remained at the wrapper-observed values:
  Project Service production
  `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
  Project Service validation
  `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
  provider win-x64
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production
  `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
  Aggregator validation
  `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
  Provider Harness
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`,
  Provider production
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`,
  Stable Reader Harness
  `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
  Stable Reader production
  `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`,
  and Sidecar production
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Generated evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task076-attempt2-20261009T040639Z/result.json`,
  SHA-256
  `65c0f00506da4e12ca4e6232ebdaadfb11f24426583b2e925cdce42d9af723be`.
  Receipt status `failure`, command identity
  `project-service-focused-coverage-exclusion`, cleanup `removed`, cleanup error
  `none`; the owned run root is absent after cleanup.
- Limits/exclusions honored: no Unity/MCP, real/private resource, target project,
  Runtime, reset, publish/install, Full Rebuild, Git staging/commit/push, AIServer,
  process-control, new attempt, wrapper retry, or unrelated source change.
  Attempt 1, TASK-075's operation failure, and R6 release remain unchanged.
- Stable handoff: source edits stopped at the failed Attempt 2 snapshot. The
  failure is attributable to the production inventory/body-route fixture, but
  diagnosis or repair requires a separately authorized next attempt.

Completed: Attempt 2 repaired the fixture result timing compile gap, validated
both build graphs, reached the TASK-076 primary fixtures, and stopped at the
first product-fixture failure with immutable generated evidence.
Next actor: User/Planner.
Next action: decide whether to authorize diagnosis and a new bounded attempt;
the independent Verifier gate was not reached.

## Attempt 2 Planner Disposition and Bounded Attribution - 2026-10-09

Received the stable FAIL/PARTIAL result; Harness and production graphs passed,
primary4/5, declared adjacent groups not reached. Attempt 1 compile finding is
closed; preserve both immutable results. Coder stopped, writer released; no
Verifier or validation rerun dispatched.

Read-only attribution limited to the failing fixture, the exact exception and
the called production Inventory enumerator. In
`SourceEpochProductionInventory.EnumerateResourcePaths`, resource-path
normalization now occurs before the directory/file branch. Thus a normal
`.meta` directory entry reaches `ManifestInvariant.NormalizeResourcePath`
before the existing file branch strips `.meta`; that invariant intentionally
rejects `.meta` resource paths. This is a local classification-order defect,
not evidence that the all-depth exclusion requirement should change.

Proposed Attempt 3: confine production repair to ordering directory exclusion
and file source/meta normalization in that enumerator. Preserve resource-path
validation, directory subtree pruning, source/meta ownership, fail-closed
boundaries and existing assertions. Do not weaken fixtures or admit `.meta`
as a manifest resource. Run the same single focused wrapper and declared
adjacent groups within600s; first failure stops. Complete PASS then admits the
declared independent Verifier automatically. No repair/run is authorized by
this proposal; ZT and existing R6 remain unchanged.

## Attempt 3 Authorization - 2026-10-09

User explicitly authorized the proposed local classification-order repair in
`SourceEpochProductionInventory.EnumerateResourcePaths`. Directory entries may
be normalized and checked for subtree exclusion in the directory branch; file
entries must first use the existing source/meta classification and normalized
source resource path. Preserve all path/ownership/reparse/security boundaries,
source/meta semantics and existing fixture assertions. No general validation
relaxation or unrelated production change is authorized.

One new unique invocation of `focused-coverage-exclusion` with the same declared
primary and adjacent groups, real Harness/production graphs and inclusive600s
hard budget. First failure stops; no retry. Complete stable PASS automatically
admits independent read-only Verifier. Attempts 1/2 remain immutable. Real
projects, Unity/MCP, Runtime publication/install and Git writes remain excluded.

## Attempt 3 Coder Result - 2026-10-09

- Role/result: `resdb.coder.deep`; functional verdict `PASS`; evidence status
  `PASS`. Attempt 3 authorization is consumed, source edits are stopped, and the
  stable snapshot admits the declared independent read-only Verifier.
- Authorized production repair completed: in
  `SourceEpochProductionInventory.EnumerateResourcePaths`, directory entries are
  now normalized and checked for excluded-subtree pruning inside the directory
  branch. File entries retain their existing source/meta classification,
  directory-meta skip, normalized source resource path, exclusion check and
  ownership behavior. No `.meta` manifest resource was admitted, and fixture
  assertions were not changed.
- Executed source identity: Git `HEAD`
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty, generated
  validation source snapshot
  `58b7464d33dea1ec2f3498270d0acc943681377443feb6fd5908d0358d80f885`.
- Sole authorized command:
  `Run-Contract-Tests.ps1 -Selector focused-coverage-exclusion -RunId task076-attempt3-20261009T041145Z -HardTimeoutSeconds 600`.
  Process exit `0`; wrapper receipt elapsed `43,926 ms`, below the inclusive
  `600 s` budget. No retry or second wrapper invocation occurred.
- Build graphs: Harness graph passed with `0` warnings and `0` errors and all 5
  declared Harness outputs validated; Production graph passed with `0` warnings
  and `0` errors and all 5 declared Production outputs validated.
- Fixture execution counts: TASK-076 primary `5/5` passed;
  ProjectBindingAdmission adjacent `22/22` passed; FullRebuildImportQueueV2
  adjacent `6/6` passed. The complete declared focused chain passed.
- Protected locks: all 10 identities remained at the wrapper-observed values:
  Project Service production
  `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
  Project Service validation
  `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`,
  provider win-x64
  `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
  Aggregator production
  `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
  Aggregator validation
  `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`,
  Provider Harness
  `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`,
  Provider production
  `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`,
  Stable Reader Harness
  `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
  Stable Reader production
  `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`,
  and Sidecar production
  `28bc999bd9bd34630d4b0034b0203f6c0e26701018a4a382740ccf1d4ef3bdad`.
- Generated evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task076-attempt3-20261009T041145Z/result.json`,
  SHA-256
  `b0d96d02a8328584031ccff1b70e28a158f673ab881eff52536a8f9fec81814d`.
  Receipt status `success`, command identity
  `project-service-focused-coverage-exclusion`, original error `none`, cleanup
  `removed`, cleanup error `none`; the owned run root is absent after cleanup.
- Limits/exclusions honored: no Unity/MCP, real/private resource or dataset,
  target project, Runtime, reset, publish/install, Full Rebuild, Git
  staging/commit/push, AIServer, process-control, wrapper retry, unrelated
  refactor or fixture weakening. Attempts 1/2, TASK-075's operation failure,
  target-project state and R6 release remain unchanged.
- Acceptance boundary: this is a complete PASS for the authorized focused source
  validation chain only. It is not Unity, runtime, real-project, device,
  performance, publication/install or release acceptance.

Completed: Attempt 3 closed the local production inventory classification-order
defect and passed both build graphs plus all `5 + 22 + 6` declared fixtures with
stable generated evidence.
Next actor: independent read-only Verifier.
Next action: review this exact stable Coder snapshot without source edits or a
second validation invocation and return one consolidated verdict/findings set.

## Attempt 3 Independent Verifier Result - 2026-10-09

Profile `resdb.verifier.deep`, exact `gpt-5.6-sol` / `max`; strictly read-only.
Functional verdict: **FAIL**. Evidence status: **PARTIAL**.
Started04:14:26Z, finished04:20:43Z, elapsed377s: above300s target, below600s hard
limit. No restore/build/test rerun, Unity/MCP, source/config/task/evidence writes.

### Consolidated findings

1. **BLOCKER as classified by Verifier: Source Epoch production watcher drops
   cross-exclusion-boundary rename events.**
   `SourceEpochProductionWorkerSession.cs:1177` computes new/old paths; line1181
   discards the event when either endpoint is excluded. AIWork -> in-scope loses
   the required addition, while in-scope -> AIWork loses the required removal.
   `SourceEpochKernel.cs:898` already handles rename endpoints independently but
   cannot receive the dropped event. If the move happens after final Inventory
   and before seal, the watcher sequence does not advance and convergence can
   miss/add stale contributions. Violates frozen cross-boundary ownership.

2. **P1 evidence gap: primary fixture does not execute real UnityResDBSettings.**
   `CoverageExclusionContractTests.cs:9` aliases the pure .NET
   `UnityResDBProjectBindingSettings`; creation/parsing at lines42/52 also uses
   that type. `UnityResDB.ProjectService.Poc.csproj:15` links
   `UnityResDBProjectBindingIdentity.cs`, not `UnityResDBSettings.cs`. Sidecar and
   Project Service production graph PASS does not establish actual Editor
   settings execution. Static actual settings code calls the shared validation
   and matcher, but frozen acceptance expressly requires real settings admission
   evidence instead of only a Harness substitute.

### Accepted evidence and closed findings

- Independently recomputed306-file source snapshot matches
  `58b7464d33dea1ec2f3498270d0acc943681377443feb6fd5908d0358d80f885`;
  staging empty. Evidence hash matches
  `b0d96d02a8328584031ccff1b70e28a158f673ab881eff52536a8f9fec81814d`.
- Receipt success/43926ms, focused5/5 +22/22 +6/6, cleanup removed.
- Consistent support for whole-segment matching, substring/file counterexamples,
  formal binding/hash, idempotent non-indexing initialization, Inventory pruning
  and body-read exclusion, Editor formal callback queue cross-boundary move and
  malformed rule rejection.
- Attempt 1 fixture timing constructor and Attempt 2 Inventory source/meta
  classification order findings are closed.

Completed: frozen source/evidence review with two consolidated findings.
Next actor: User/Planner.
Next action: decide bounded repair/evidence closure after responsibility alignment;
TASK-075 remains paused. No new attempt or operational action authorized.

## Attempt 3 Planner Disposition - 2026-10-09

Persisted the independent report without a duplicate implementation audit. Do
not interpret focused33/33 as overall source acceptance. No new repair or run
dispatched. Both roles stopped; active writer none. Preserve attempts1/2/3,
R6 and target state.

Apply repeated-repair design-review workflow before another dispatch: the
required real entry was bypassed in acceptance evidence, and Source Epoch
watcher responsibilities must be reconciled with the accepted Full Rebuild v2
Unity-callback/initial-inventory product boundary. Verifier's finding severity
is retained above; no claim is made that this watcher is proven to be on the
current ZT v2 normal path. Align that applicability and the real Editor evidence
entry using existing evidence before User chooses the next bounded work. This
does not reopen the accepted arbitrary-depth AIWork exclusion requirement.

## Dated Scope and Evidence Alignment - 2026-10-09

User continued after the proposed coherent v2 solution route. This section
governs future stages; it does not rewrite earlier attempts, grant a new source
run, or retroactively turn Attempt 3 FAIL into PASS.

### Responsibility and finding disposition

- Current task accepts v2 only: one initial Inventory and Unity import callbacks
  queued for serial incremental application. Cross-exclusion moves must preserve
  the in-scope endpoint's addition/removal; both excluded endpoints are ignored.
- Existing source dispatch at `SourceEpochWorkerGate` separates the v2 single
  Inventory path from legacy `SourceEpochKernel.RunAsync`. OS watcher activation
  occurs in the latter. `FullRebuildImportQueueV2ContractTests` already asserts
  publication with `!session.WatcherStarted`. Construction of the dormant watcher
  object is not evidence of OS watcher activation.
- Attempt 3 watcher finding is retained as a known legacy-route defect, deferred
  outside current v2 acceptance. Its historical BLOCKER label remains in the
  original report, with current applicability clarified here. Before any future
  supported legacy-route use, separately decide repair/retirement; this alignment
  neither promises legacy correctness nor starts a blanket legacy removal.
- The real `UnityResDBSettings` execution gap remains OPEN. Shared binding tests
  and .NET production builds do not close it. Current identity contract now
  explicitly separates concrete roots/resource paths from v2 exclusion rules.

### Continuous stage S4: next source attempt and independent review

Authorized as Attempt 4 below. Keep the existing deep profiles and
sole-writer/automatic admitted read-only Verifier chain.

- Add one bounded Editor NUnit class
  `Tests/Editor/CoverageExclusionSettingsTests.cs` in the existing test assembly,
  executing real `UnityResDBSettings.Parse`/`ContainsPath`, not a replacement
  implementation or Unity API stubs in the .NET graph.
- Four named tests: `RecursiveDirectoryRuleIsAdmittedAndPreserved`,
  `WholeDirectorySegmentsAndConcretePrefixesMatch`,
  `InvalidRulesAndResourceRootsAreRejected`,
  `RealEditorSettingsMatchFormalBindingIdentity`.
- Use canonical generated in-memory settings and the existing Fixture `Assets`
  root for actual Unity root validation at execution time. Check root/deep
  exclusions, substring and ordinary-file counterexamples, concrete prefixes,
  invalid rules/roots, ordered rules and project/instance/settings hash equality
  with formal binding on the same bytes/root. Do not save target settings,
  initialize a live binding, create user resources or start indexing.
- Reuse existing production grammar/matcher and existing test helpers where
  appropriate. Routine test code and directly required test helpers are in scope;
  production behavior or historical selector changes need disposition first.
- Disclose the original .NET fixture as shared binding evidence, not executed
  real Editor evidence. Preserve its assertions and the existing33/33 result.
- Source result includes exact new test names/files and stable hashes, existing
  wrapper33/33 provenance and v2 no-watcher evidence. No new .NET wrapper run is
  necessary for Editor-test-only changes; if a production/shared compiled surface
  must change, stop for scope/verification decision rather than silently expanding.
- Independent review covers original finding applicability, test use of the
  actual settings class and directly adjacent risks only, target300/hard600s.
  It may conclude source READY_FOR_FIXTURE with Editor execution PENDING; this is
  not overall TASK-076 DONE. No Unity/build/test rerun in this source stage.

### Subsequent operational stages, each separately authorized

S5: publish a new immutable workspace `dist/<version>-<release-id>` Package and
matching Runtime, preserve R6, verify payload/provenance. Install that exact
release into FixtureProject while User closes/reopens Unity. Source-linked
testing or changing R6 in place cannot substitute for distribution acceptance.

S6: in user-opened FixtureProject, run only the four named Editor tests above,
once, against the installed new Package. Bind actual project/package/release,
test counts/results and cleanup. No Full Rebuild, live Initialize, source-tree
enumeration or resource creation. First failure stops without retry. Stable
result admits one original-gap/immediate-regression independent evidence review.
Overall DONE requires actual Editor execution PASS and accepted scoped evidence;
mere source readiness cannot close the open real-settings gap.

S7: return to TASK-075, update its consumed-release identity before installation,
install the same Fixture-validated version into ZT, then separately authorized
Initialize/readiness and risk admission. Named real queue reset retains its
own exact-target authorization. No automatic Full Rebuild follows readiness.

S8: one separately authorized TASK-075 representative Full Rebuild v2 with named
start/cancel owner,600s product target and750s supported Cancel deadline, measured
cost/storage/query evidence and declared independent review. Reuse internal
stages, not separate task cards for each routine handoff.

Current state: source stage prepared; neither agent started. Operational stages
remain NOT AUTHORIZED. ZT, Fixture and immutable R6 state unchanged by this
documentation alignment. No code changes, new builds/tests or Git publication.

## S4 Attempt 4 Authorization - 2026-10-09

User explicitly authorized the prepared real Editor test source stage and its
automatic independent original-finding review. Execute only the S4 scope above:
four named Editor tests/direct test helpers, existing production APIs and bounded
static checks. No Unity execution, .NET wrapper rerun, production behavior change,
release/install, real-project mutation, new attempt or Git publication.

Profiles `resdb.coder.deep` and `resdb.verifier.deep`, exact `gpt-5.6-sol` / `max`.
One source writer then independent read-only reviewer; parent waits. Coder appends
an immutable Attempt 4 source result with touched files/test hashes, existing
33/33 and v2 non-watcher provenance, precise NOT RUN and READY_FOR_FIXTURE or
failure state. Actual Editor execution remains PENDING; task cannot become DONE
from this source stage. First scope/validation failure stops for disposition.

## S4 Attempt 4 Coder Result - 2026-10-09

Immutable result: `READY_FOR_FIXTURE`. Functional verdict: `INCONCLUSIVE`
pending the authorized future Editor execution. Evidence status: `PARTIAL`.
Source edits are stopped at this stable handoff, and the declared independent
read-only original-gap/immediate-regression review is admitted.

- Role/scope: `resdb.coder.deep`; implemented only the authorized S4 real Editor
  test source. Git `HEAD` remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging was empty at dispatch and
  remained empty. The large pre-existing dirty/protected state was preserved.
- Touched files: added
  `Packages/com.rice.unity-resdb/Tests/Editor/CoverageExclusionSettingsTests.cs`
  and appended this immutable result to the existing untracked task card. No
  `.meta`, production/shared source, asmdef, selector, wrapper or resource file
  was created or changed by Attempt 4.
- Added exactly four Editor NUnit tests:
  `RecursiveDirectoryRuleIsAdmittedAndPreserved`,
  `WholeDirectorySegmentsAndConcretePrefixesMatch`,
  `InvalidRulesAndResourceRootsAreRejected`, and
  `RealEditorSettingsMatchFormalBindingIdentity`.
- Test implementation uses the existing Editor test assembly and its production
  assembly friendship. It resolves the open Fixture project root from
  `Application.dataPath`, requires the real `Assets` folder through
  `AssetDatabase`, generates canonical settings bytes in memory with existing
  `UnityResDBProjectBindingSettings.CreateAdoptionBytes`, and executes real
  `UnityResDBSettings.Parse`/`ContainsPath`. It does not provide a replacement
  grammar, matcher, Unity stub or pure .NET substitute.
- Covered source assertions: accepted `**/AIWork/**`; root and deep directory plus
  subtree exclusion; containing-directory retention; AIWorker/MyAIWork and
  ordinary-file counterexamples; bounded concrete-prefix exclusion; outside-root
  rejection by `ContainsPath`; absolute, traversal, backslash, control,
  unsupported-wildcard, outside-root concrete rule, bare Packages and missing
  Unity-folder failures; canonical rule ordering; and project ID, instance ID,
  settings hash, root, roots and excludes equality between real Editor settings
  and formal binding parsed from the exact same bytes/root.
- New test source SHA-256:
  `2a8c07a724abeaa6564bd81fbdcaf27eea693fa7f62ccdaabfbd572b4cd054e6`.
  Bounded static fingerprint: `[Test]` count `4`; exact named-test count `4`;
  real settings parse references `2`; `ContainsPath` assertions `12`; formal
  binding parse references `1`; forbidden lifecycle/write helper matches `0`.
- Attempt 3 remains immutable shared-binding/generated evidence, not real Editor
  execution: source snapshot
  `58b7464d33dea1ec2f3498270d0acc943681377443feb6fd5908d0358d80f885`;
  receipt
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task076-attempt3-20261009T041145Z/result.json`,
  verified SHA-256
  `b0d96d02a8328584031ccff1b70e28a158f673ab881eff52536a8f9fec81814d`;
  historical focused counts `5/5 + 22/22 + 6/6 = 33/33`. The unchanged shared
  fixture `CoverageExclusionContractTests.cs` has SHA-256
  `d8868ad5dc02631efa87c33b5a4520b2bd70af6a7b18e02d33309bfaf4e1eb87`.
- Current v2 non-watcher provenance is unchanged: `SourceEpochWorkerGate.cs`
  keeps the v2 single-Inventory branch separate from the legacy
  `SourceEpochKernel.RunAsync` watcher branch, SHA-256
  `65ec99af3e1b66681d70035c0550ed6d44f2b10e758d172f993e1160e6fd6a5a`;
  `FullRebuildImportQueueV2ContractTests.cs` asserts
  `!session.WatcherStarted`, SHA-256
  `bd823f884394190b3816d244eba8247d6b105d2613c4c9020e99df9e5c7f5567`.
  These are source and historical generated-test references only; no v2 route was
  executed in Attempt 4, and the deferred legacy watcher defect was not repaired.
- Checks actually run were bounded source reads, exact-name/count/API searches,
  forbidden-call search, targeted status/staging inspection and SHA-256 reads.
  Unity, MCP, CLI, build, NUnit, .NET wrapper and the four Editor tests were
  **NOT RUN**. Real Editor evidence therefore remains **PENDING** for S6 against
  the separately published and installed immutable release.
- Limits honored: no target settings/live binding writes, Initialize, Service,
  Worker, indexing, resource creation, real-project mutation, release,
  publication/install, Runtime, Full Rebuild, private resources, AIServer,
  child agents, staging/commit/push or legacy watcher repair. TASK-075 and R6
  remain unchanged. This source readiness is not overall TASK-076 completion.

Completed: added the four bounded real Editor settings tests and recorded a
stable source-only `READY_FOR_FIXTURE` handoff with Editor execution pending.
Next actor: independent read-only Verifier.
Next action: review the original real-settings evidence gap and directly adjacent
regression risks on this exact source snapshot without edits or test execution.

## S4 Attempt 4 Independent Verifier Result - 2026-10-09

Profile `resdb.verifier.deep`, exact `gpt-5.6-sol` / `max`; read-only original-gap
and immediate-regression review. No findings.

- Functional verdict: **SOURCE PASS / READY_FOR_FIXTURE**.
- Evidence status: **PARTIAL**.
- Editor execution: **PENDING / NOT RUN**.
- Started2026-10-09 12:38:50+08:00, finished12:40:49+08:00, elapsed119s;
  within target300s/hard600s.
- Confirmed HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty,
  new test SHA-256
  `2a8c07a724abeaa6564bd81fbdcaf27eea693fa7f62ccdaabfbd572b4cd054e6`.
- `CoverageExclusionSettingsTests.cs:16` contains exactly four authorized NUnit
  tests. Lines21-49 use real `UnityResDBSettings.Parse`/`ContainsPath` for root/deep
  AIWork, containing directories, substring/file negatives, concrete prefixes
  and outside-root behavior.
- Lines52-90 cover malformed rules/roots: absolute, traversal, backslash, control,
  unsupported wildcard, outside-root concrete prefix, bare Packages and missing
  Unity folders. Lines94-111 compare real Editor settings/formal binding on the
  same bytes/root, including project/instance/settings hash, root/roots and
  ordered exclusions.
- Actual APIs at `UnityResDBSettings.cs:214` and matcher use at line398 are reached;
  test assembly references/friend visibility and Fixture testables support future
  Unity compilation/discovery. This static evidence is not a Unity compile PASS.
- Legacy watcher finding remains deferred outside v2: `SourceEpochWorkerGate.cs:1166`
  uses single Inventory for v2, with legacy alone entering Kernel.RunAsync.
  `FullRebuildImportQueueV2ContractTests.cs:57` retains `!session.WatcherStarted`.
- Historical33/33 remains shared/Worker evidence only. No Unity, build, NUnit,
  wrapper, restore, source/task/config/evidence or Git mutation occurred.

Completed: original-gap source readiness accepted without findings.
Next actor: User/Planner.
Next action: preserve READY_FOR_FIXTURE and separately authorize S5/S6 immutable
local release, Fixture installation and one four-test Editor execution.

## S4 Planner Disposition - 2026-10-09

Accepted the independent source readiness result and persisted it without
duplicate code audit or rerun. Both agents stopped; active writer none. Task
remains DOING because real Editor execution evidence is OPEN/PENDING. Original
Attempt3 FAIL and all earlier evidence remain immutable. No release, consumer
installation, Unity action, Full Rebuild, commit or push performed.

Next coherent operational proposal is S5/S6 exactly as declared above: new
workspace-local immutable Package/Runtime, same-release Fixture installation
while User closes/reopens Unity, then exactly the four named Editor tests and
one original-gap evidence review. ZT continuation remains in TASK-075 after
the Fixture gate. None of those operational actions is implied by source PASS.
## S5/S6 Operational Authorization - 2026-10-09

User accepted the proposed continuous new local Package/Runtime release,
Fixture installation, exactly four named Editor tests and original-gap evidence
review. Parent operates the named stages, waits for reviewer completion. First
failure stops; no retry, source repair, Full Rebuild or ZT operation authorized.
User owns normal Fixture close/reopen; unrelated Unity processes and old bridge
processes must not be terminated. Preserve R6 and existing configurations,
databases, observations and immutable evidence.

Test delivery detail discovered before publication: current publisher excludes
Tests by the accepted distribution contract. Preserve that product policy and
publisher source. Prepare a separate owned temporary validation UPM package
under `.codex-artifacts/task076-fixture-20261009/validation-package`, containing
only the exact hash-bound four-test source and its existing test assembly
definition. Reference the actual installed release Editor assembly, with no
source-linked ResDB override. Temporarily add only that validation dependency
and testables entry to Fixture; preserve every pre-existing unrelated dependency
and testables entry. Remove the temporary dependency after test-result capture
and retain its exact artifact hashes for review. It does not enter product
release.json, Runtime or user Assets, create test resources or initiate an
index. This is test delivery within the authorized four-test execution, not a
new product packaging feature or additional suite.

## S5 Publication and Fixture Installation Result - 2026-10-09

Local publication/closed-Fixture installation: **PASS**.
Overall evidence: **PARTIAL / WAITING_USER_REOPEN**; S6 Editor execution NOT RUN.

- New immutable release `dist/0.3.0-preview.1-task076-s5-20261009`.
- Sole publisher invocation `Publish.ps1 -ReleaseId task076-s5-20261009`, exit0,
  elapsed93276ms. Existing pinned locked restore and production self-contained
  win-x64 publish/Verify-Distribution completed. Log includes compatible runtime
  native SQLite3.53.3 inspection; no index/database operation was started.
- Package141 and Runtime244 inventory entries independently length/hash checked.
  Release SHA-256
  `509a27b12c66047dc96bd2e740ddd460bcd6a4a2d4879155fb69a0ffd3af76de`;
  Runtime manifest SHA-256
  `a3d46050df010b1811ff9756dc866a56111e337ba45139b0fd1228a8f73100f9`.
- All12 publisher-observed lock files unchanged (includes the10 protected
  validation/source locks plus Sidecar.Tests and parser-selection locks).
- Admission found Fixture Unity/Service/Worker absent. Existing two R6
  mcp-bridge processes retained; unrelated miniGame Unity/import workers untouched.
  Named Service/Worker/publisher locks unoccupied, index request/claim absent,
  Worker/publication staging empty.
- Packaged `Install-ClientRuntime.ps1 -ReleaseRoot <new-release>
  -ProjectRoot <Fixture> -Activate` exit0; installation/launcher checks10960ms.
  Project launcher `-ValidateOnly` exit0; active Runtime selects
  `releases/task076-s5-20261009/win-x64` with matching manifest hash.
- ResDB UPM reference changed only to the new immutable Package. Temporary
  four-test companion dependency/testables added as recorded above; pre-existing
  unrelated dependencies and testables preserved. No Tests were injected into
  the product release, and no publisher implementation was changed.
- Companion test source SHA-256 remains
  `2a8c07a724abeaa6564bd81fbdcaf27eea693fa7f62ccdaabfbd572b4cd054e6`;
  exactly the accepted four-test class and test asmdef, not other suites.
- Fixture authoritative settings/formal binding/active pointer unchanged.
  Current generation remains `4888ee89-4afb-4c7b-accd-791d9057207e`; database
  SHA-256 remains
  `1b0b09afeda6b5e5ac05bab2f13a540889c4c34ab666e4c88b6ead1df6f21643`.
  R6 release/installed payload retained; ZT unchanged; staging empty.
- Operational driver/immutable before/results/logs are under
  `.codex-artifacts/task076-fixture-20261009/`. No Git stage/commit/push.
- NOT RUN: Unity launch/reopen, live Editor compile/discovery, four NUnit tests,
  real Initialize/reset/Service start, Full Rebuild, resources/private Dataset,
  other suites or runtime performance. Parent has not claimed S6 PASS or task DONE.

Completed: S5 new local release and closed-Fixture installation validated.
Next actor: User.
Next action: normally reopen FixtureProject and confirm compilation; parent then
continues the already authorized single four-test S6 and evidence review.

## S6 Four-Test Editor Execution Result - 2026-10-09

Operator verdict: **PASS**. Independent evidence review pending.

- User normally reopened FixtureProject. Existing unityMCP connected to exact
  `FixtureProject@b2b34e7c28dc27fc`, project root verified, Unity2022.3.47f1,
  not BatchMode, compiling/updating false; Error Console baseline0.
- Read-only loaded-assembly/PackageInfo probe binds actual Editor assembly to
  immutable S5 package root and actual four-test assembly to the temporary
  validation package. Exact four test names loaded. Initial direct internal-type
  probe was rejected by CodeDom access protection; retained as orchestration
  evidence, then corrected using read-only reflection. No test had run at that
  point; no source change, assertion bypass or test retry occurred.
- One `unityMCP.run_tests` EditMode invocation with exact assembly and four full
  method-name filters. Job `616c3ec4ff514fa2b7f0ecc9891e9b48`; status succeeded;
  total4/passed4/failed0/skipped0. All four named tests return Passed.
- Job started1791525170801ms, finished1791525174269ms: job wall3468ms;
  Unity test summary duration0.708966s. These are test timings, not rebuild timings.
  One completion-wait `get_test_job` call, no polling loop or rerun.
- Real Editor execution closes the previously missing runtime evidence at the
  operator layer: arbitrary-depth whole-directory exclusion, concrete prefixes,
  negative names/files, invalid rules/roots, and real/formal identity/hash equality.
- Post-test Error Console0. Temporary dependency/testables entry removed,
  normal UPM Resolve requested once; final UPM lock no longer has validation
  dependency. Original unrelated dependencies/testables preserved. Exact test
  source and immutable results retained solely as review evidence outside product
  release; no companion was added to user Assets.
- Final package/source closure:129 released Editor files match current source
  and release inventories. Companion test SHA-256 unchanged
  `2a8c07a724abeaa6564bd81fbdcaf27eea693fa7f62ccdaabfbd572b4cd054e6`.
  `s6-test-result.json` SHA-256
  `d1d60cf0b66923faf59b593033d828899055036fdda1a51b5cabd5e05cc93145`.
- Settings, formal configuration, active pointer/generation and database hashes
  unchanged from install. Generation `4888ee89-4afb-4c7b-accd-791d9057207e`, DB
  SHA-256 `1b0b09afeda6b5e5ac05bab2f13a540889c4c34ab666e4c88b6ead1df6f21643`.
  Worker/publication staging0. Service started normally on human Editor reopen
  using new S5 Runtime; not a Planner service launch or a new index.
- Stable receipts under `.codex-artifacts/task076-fixture-20261009/`:
  `s6-admission.json`, `s6-test-start.json`, `s6-test-result.json`,
  `s6-console-and-cleanup-state.json`, `s6-final-state.json`,
  `s6-upm-cleanup.json`, `s6-after-upm-resolve.json`,
  `validation-dependency-removed.json`, and S5 install/publication receipts.
- NOT RUN: Full Rebuild, Initialize/reset, private Dataset/real resource content,
  other NUnit suites, extra builds/restores/selectors, ZT operation, performance,
  callback resource test, legacy watcher repair or Git stage/commit/push.

Completed: one four-test actual Fixture Editor run4/4 and temporary dependency
cleanup with stable protected state and installed-release evidence.
Next actor: independent read-only Verifier.
Next action: original-gap evidence review plus directly adjacent release/install
and temporary-test cleanup, target300/hard600s, no test/build/Unity rerun.

## S6 Independent Evidence Verifier Result - 2026-10-09

Profile `resdb.verifier.deep`, exact `gpt-5.6-sol` / `max`.
Functional verdict: **PASS for declared v2 exclusion/Fixture settings scope**.
Evidence status: **PASS, scoped**. Findings: none (no BLOCKER/P1/FOLLOW-UP).
Original real `UnityResDBSettings` execution evidence gap: **CLOSED**.

- Accepted test source hash matches both source and retained validation package;
  actual loaded Editor resolves to exact S5 release Package. One exact four-test
  EditMode job4/4,0 failed/skipped, duration0.708966s, job wall3468ms.
- Initial CodeDom access error was pre-test read-only orchestration, corrected
  with reflection; not product/test failure, source modification, assertion
  bypass or retry.
- Release binding accepted: SHA-256
  `509a27b12c66047dc96bd2e740ddd460bcd6a4a2d4879155fb69a0ffd3af76de`;
  Runtime manifest
  `a3d46050df010b1811ff9756dc866a56111e337ba45139b0fd1228a8f73100f9`;
  Package141/Runtime244 files. Installed Runtime manifest independently matched.
- Product release contains no Tests paths. Companion contains one accepted test
  class and existing test asmdef referencing the installed Editor assembly.
- All129 declared released Editor files independently rehashed against current
  source and S5 payload:0 missing/mismatched.
- Cleanup accepted: temporary dependency/testables removed, UPM lock entry absent,
  original ResDB testable preserved; Fixture manifest hash matches cleanup receipt.
- Protected settings/formal configuration/active pointer/generation and DB hash
  unchanged; all three staging counts0. Historical33/33 supports shared/Worker
  layer only; actual4/4 closes real Editor execution gap.
- Strictly read-only; no Unity/build/test/restore/wrapper or mutations. Review
  started2026-10-09 13:56:02+08:00, finished13:58:51+08:00, elapsed169s,
  within300s target/600s hard limit.
- Scope limits: no ZT/private resources, Full Rebuild, callback-resource test,
  other suites, performance, representative or release-wide acceptance. Legacy
  watcher remains deferred outside v2 under the dated responsibility alignment.

Completed: original-gap and adjacent operational evidence review PASS.
Next actor: User/Planner.
Next action: scoped task closure then TASK-075 same-release operational alignment.

## Planner Scoped Closure - 2026-10-09

Accepted independent PASS and closed TASK-076 as **DONE** for the explicitly
revised v2 exclusion semantics and Fixture real-settings acceptance. Preserved
all historical FAIL/PARTIAL records and legacy watcher deferral. Sole reviewer
stopped; no active writer. No duplicate audit or rerun.

New accepted local release is immutable S5; R6 remains retained. Source/generated
33/33, S4 source readiness, local distribution/Fixture install and actual Editor
4/4 evidence are distinct accepted layers. No representative rebuild/performance
or Git publication is claimed. TASK-075 must adopt this exact release under its
next named authorization; existing ZT R6 must not be treated as already updated.
